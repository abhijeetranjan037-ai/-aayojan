using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.Common.Models;
using EventManagement.Application.DTOs.Auth;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Constants;
using EventManagement.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EventManagement.Infrastructure.Services;

public sealed class AuthService(
    UserManager<ApplicationUser> userManager,
    IUnitOfWork unitOfWork,
    IJwtTokenService jwtTokenService,
    INotificationService notificationService,
    IOptions<JwtSettings> jwtOptions,
    IHostEnvironment environment,
    ILogger<AuthService> logger) : IAuthService
{
    private readonly JwtSettings _jwtSettings = jwtOptions.Value;

    public async Task<AuthResponseDto> RegisterAsync(
        RegisterRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var existingUser = await userManager.FindByEmailAsync(normalizedEmail);
        if (existingUser is not null)
        {
            throw new ConflictException($"An account with email '{normalizedEmail}' already exists.");
        }

        var user = new ApplicationUser
        {
            UserName = normalizedEmail,
            Email = normalizedEmail,
            EmailConfirmed = true,
            FullName = request.FullName.Trim(),
            PhoneNumber = request.PhoneNumber?.Trim(),
            Department = request.Department?.Trim(),
            JobTitle = request.JobTitle?.Trim(),
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var createResult = await userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            throw new ValidationAppException(ToErrorDictionary(createResult));
        }

        // Public self-registration is restricted to Participant to prevent privilege escalation.
        var roleResult = await userManager.AddToRoleAsync(user, AppRoles.Participant);
        if (!roleResult.Succeeded)
        {
            throw new ValidationAppException(ToErrorDictionary(roleResult));
        }

        logger.LogInformation("Registered new participant user {Email} ({UserId})", user.Email, user.Id);
        return await IssueTokensAsync(user, cancellationToken);
    }

    public async Task<AuthResponseDto> LoginAsync(
        LoginRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            throw new UnauthorizedException("Invalid email or password.");
        }

        if (!user.IsActive)
        {
            throw new ForbiddenException("Your account has been deactivated. Please contact an administrator.");
        }

        if (await userManager.IsLockedOutAsync(user))
        {
            throw new ForbiddenException("Account is temporarily locked due to multiple failed login attempts.");
        }

        var validPassword = await userManager.CheckPasswordAsync(user, request.Password);
        if (!validPassword)
        {
            await userManager.AccessFailedAsync(user);
            throw new UnauthorizedException("Invalid email or password.");
        }

        await userManager.ResetAccessFailedCountAsync(user);
        logger.LogInformation("User {Email} logged in successfully", user.Email);
        return await IssueTokensAsync(user, cancellationToken);
    }

    public async Task<AuthResponseDto> RefreshTokenAsync(
        RefreshTokenRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var storedToken = await unitOfWork.RefreshTokens.Query()
            .Include(r => r.User)
            .FirstOrDefaultAsync(r => r.Token == request.RefreshToken, cancellationToken);

        if (storedToken is null || !storedToken.IsActive)
        {
            throw new UnauthorizedException("Invalid or expired refresh token.");
        }

        if (!storedToken.User.IsActive)
        {
            throw new ForbiddenException("User account is deactivated.");
        }

        var newRefreshTokenValue = jwtTokenService.GenerateRefreshToken();
        storedToken.RevokedAtUtc = DateTime.UtcNow;
        storedToken.ReplacedByToken = newRefreshTokenValue;
        unitOfWork.RefreshTokens.Update(storedToken);

        var roles = await userManager.GetRolesAsync(storedToken.User);
        var (accessToken, expiresAtUtc) = jwtTokenService.GenerateAccessToken(storedToken.User, roles);

        await unitOfWork.RefreshTokens.AddAsync(new RefreshToken
        {
            UserId = storedToken.UserId,
            Token = newRefreshTokenValue,
            ExpiresAtUtc = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays),
            CreatedAtUtc = DateTime.UtcNow
        }, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new AuthResponseDto(
            accessToken,
            newRefreshTokenValue,
            expiresAtUtc,
            MapUserProfile(storedToken.User, roles));
    }

    public async Task RevokeRefreshTokenAsync(
        string userId,
        RefreshTokenRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var storedToken = await unitOfWork.RefreshTokens.FirstOrDefaultAsync(
            r => r.Token == request.RefreshToken && r.UserId == userId,
            cancellationToken);

        if (storedToken is null || !storedToken.IsActive)
        {
            throw new BadRequestException("Refresh token is invalid or already revoked.");
        }

        storedToken.RevokedAtUtc = DateTime.UtcNow;
        unitOfWork.RefreshTokens.Update(storedToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<ForgotPasswordResponseDto> ForgotPasswordAsync(
        ForgotPasswordRequestDto request,
        CancellationToken cancellationToken = default)
    {
        const string genericMessage = "If an account exists for that email, a password reset instruction has been sent.";

        var email = request.Email.Trim().ToLowerInvariant();
        var user = await userManager.FindByEmailAsync(email);
        if (user is null || !user.IsActive)
        {
            return new ForgotPasswordResponseDto(genericMessage);
        }

        var resetToken = await userManager.GeneratePasswordResetTokenAsync(user);
        await notificationService.SendPasswordResetAsync(user.Id, user.Email!, resetToken, cancellationToken);

        // Expose reset token only in Development so local Swagger/API testing works without an SMTP server.
        return new ForgotPasswordResponseDto(
            genericMessage,
            environment.IsDevelopment() ? resetToken : null);
    }

    public async Task ResetPasswordAsync(
        ResetPasswordRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            throw new BadRequestException("Invalid password reset request.");
        }

        var result = await userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
        if (!result.Succeeded)
        {
            throw new ValidationAppException(ToErrorDictionary(result));
        }

        user.UpdatedAtUtc = DateTime.UtcNow;
        await userManager.UpdateAsync(user);

        // Revoke all active refresh tokens upon password reset.
        var activeTokens = await unitOfWork.RefreshTokens.FindAsync(
            r => r.UserId == user.Id && r.RevokedAtUtc == null,
            cancellationToken);

        foreach (var token in activeTokens)
        {
            token.RevokedAtUtc = DateTime.UtcNow;
            unitOfWork.RefreshTokens.Update(token);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Password reset completed for {Email}", user.Email);
    }

    public async Task<UserProfileDto> GetProfileAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId)
            ?? throw new NotFoundException("User profile not found.");

        var roles = await userManager.GetRolesAsync(user);
        return MapUserProfile(user, roles);
    }

    public async Task<UserProfileDto> UpdateProfileAsync(
        string userId,
        UpdateProfileRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId)
            ?? throw new NotFoundException("User profile not found.");

        user.FullName = request.FullName.Trim();
        user.PhoneNumber = request.PhoneNumber?.Trim();
        user.Department = request.Department?.Trim();
        user.JobTitle = request.JobTitle?.Trim();
        user.UpdatedAtUtc = DateTime.UtcNow;

        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            throw new ValidationAppException(ToErrorDictionary(result));
        }

        var roles = await userManager.GetRolesAsync(user);
        return MapUserProfile(user, roles);
    }

    public async Task ChangePasswordAsync(
        string userId,
        ChangePasswordRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId)
            ?? throw new NotFoundException("User not found.");

        var result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            throw new ValidationAppException(ToErrorDictionary(result));
        }

        user.UpdatedAtUtc = DateTime.UtcNow;
        await userManager.UpdateAsync(user);
    }

    private async Task<AuthResponseDto> IssueTokensAsync(
        ApplicationUser user,
        CancellationToken cancellationToken)
    {
        var roles = await userManager.GetRolesAsync(user);
        var (accessToken, expiresAtUtc) = jwtTokenService.GenerateAccessToken(user, roles);
        var refreshTokenValue = jwtTokenService.GenerateRefreshToken();

        await unitOfWork.RefreshTokens.AddAsync(new RefreshToken
        {
            UserId = user.Id,
            Token = refreshTokenValue,
            ExpiresAtUtc = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays),
            CreatedAtUtc = DateTime.UtcNow
        }, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new AuthResponseDto(
            accessToken,
            refreshTokenValue,
            expiresAtUtc,
            MapUserProfile(user, roles));
    }

    private static UserProfileDto MapUserProfile(ApplicationUser user, IList<string> roles)
        => new(
            user.Id,
            user.FullName,
            user.Email ?? string.Empty,
            user.PhoneNumber,
            user.Department,
            user.JobTitle,
            roles.ToList(),
            user.IsActive,
            user.CreatedAtUtc);

    private static Dictionary<string, string[]> ToErrorDictionary(IdentityResult result)
        => result.Errors
            .GroupBy(e => e.Code)
            .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());
}

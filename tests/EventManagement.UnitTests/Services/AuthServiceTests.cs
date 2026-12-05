using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.Common.Models;
using EventManagement.Application.DTOs.Auth;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Constants;
using EventManagement.Domain.Entities;
using EventManagement.Infrastructure.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace EventManagement.UnitTests.Services;

public sealed class AuthServiceTests
{
    private readonly Mock<UserManager<ApplicationUser>> _userManagerMock;
    private readonly Mock<IUnitOfWork> _uowMock = new();
    private readonly Mock<IRepository<RefreshToken>> _refreshRepoMock = new();
    private readonly Mock<IJwtTokenService> _jwtMock = new();
    private readonly Mock<INotificationService> _notificationMock = new();
    private readonly Mock<IHostEnvironment> _envMock = new();
    private readonly Mock<ILogger<AuthService>> _loggerMock = new();
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        var store = new Mock<IUserStore<ApplicationUser>>();
        _userManagerMock = new Mock<UserManager<ApplicationUser>>(
            store.Object, null!, null!, null!, null!, null!, null!, null!, null!);

        _uowMock.Setup(u => u.RefreshTokens).Returns(_refreshRepoMock.Object);
        _uowMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        _jwtMock.Setup(j => j.GenerateAccessToken(It.IsAny<ApplicationUser>(), It.IsAny<IEnumerable<string>>()))
            .Returns(("jwt-access-token", DateTime.UtcNow.AddHours(1)));
        _jwtMock.Setup(j => j.GenerateRefreshToken()).Returns("refresh-token-value");

        _envMock.Setup(e => e.EnvironmentName).Returns(Environments.Development);

        var jwtOptions = Options.Create(new JwtSettings
        {
            Secret = "TestSecretKeyAtLeast32CharactersLong!",
            Issuer = "Aayojan.API",
            Audience = "Aayojan.Client",
            AccessTokenExpirationMinutes = 60,
            RefreshTokenExpirationDays = 7
        });

        _sut = new AuthService(
            _userManagerMock.Object,
            _uowMock.Object,
            _jwtMock.Object,
            _notificationMock.Object,
            jwtOptions,
            _envMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task RegisterAsync_WhenEmailAlreadyExists_ThrowsConflictException()
    {
        _userManagerMock.Setup(m => m.FindByEmailAsync("ananya@xyzevents.com"))
            .ReturnsAsync(new ApplicationUser { Email = "ananya@xyzevents.com" });

        var act = () => _sut.RegisterAsync(new RegisterRequestDto("Ananya", "ananya@xyzevents.com", "Password@123!"));

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task RegisterAsync_WhenValid_AssignsParticipantRoleAndIssuesTokens()
    {
        _userManagerMock.Setup(m => m.FindByEmailAsync("ananya@xyzevents.com")).ReturnsAsync((ApplicationUser?)null);
        _userManagerMock.Setup(m => m.CreateAsync(It.IsAny<ApplicationUser>(), "Password@123!"))
            .ReturnsAsync(IdentityResult.Success);
        _userManagerMock.Setup(m => m.AddToRoleAsync(It.IsAny<ApplicationUser>(), AppRoles.Participant))
            .ReturnsAsync(IdentityResult.Success);
        _userManagerMock.Setup(m => m.GetRolesAsync(It.IsAny<ApplicationUser>()))
            .ReturnsAsync([AppRoles.Participant]);

        var result = await _sut.RegisterAsync(new RegisterRequestDto("Ananya Iyer", "ananya@xyzevents.com", "Password@123!"));

        result.AccessToken.Should().Be("jwt-access-token");
        result.RefreshToken.Should().Be("refresh-token-value");
        result.User.Roles.Should().ContainSingle().Which.Should().Be(AppRoles.Participant);
        _refreshRepoMock.Verify(r => r.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task LoginAsync_WhenPasswordInvalid_ThrowsUnauthorizedException()
    {
        var user = new ApplicationUser { Id = "u1", Email = "user@xyzevents.com", IsActive = true };
        _userManagerMock.Setup(m => m.FindByEmailAsync("user@xyzevents.com")).ReturnsAsync(user);
        _userManagerMock.Setup(m => m.IsLockedOutAsync(user)).ReturnsAsync(false);
        _userManagerMock.Setup(m => m.CheckPasswordAsync(user, "WrongPass")).ReturnsAsync(false);
        _userManagerMock.Setup(m => m.AccessFailedAsync(user)).ReturnsAsync(IdentityResult.Success);

        var act = () => _sut.LoginAsync(new LoginRequestDto("user@xyzevents.com", "WrongPass"));

        await act.Should().ThrowAsync<UnauthorizedException>();
    }

    [Fact]
    public async Task LoginAsync_WhenUserInactive_ThrowsForbiddenException()
    {
        var user = new ApplicationUser { Id = "u1", Email = "user@xyzevents.com", IsActive = false };
        _userManagerMock.Setup(m => m.FindByEmailAsync("user@xyzevents.com")).ReturnsAsync(user);

        var act = () => _sut.LoginAsync(new LoginRequestDto("user@xyzevents.com", "Password@123!"));

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task LoginAsync_WhenValid_ReturnsTokensAndProfile()
    {
        var user = new ApplicationUser
        {
            Id = "u1",
            FullName = "Priya Sharma",
            Email = "priya@xyzevents.com",
            IsActive = true
        };
        _userManagerMock.Setup(m => m.FindByEmailAsync("priya@xyzevents.com")).ReturnsAsync(user);
        _userManagerMock.Setup(m => m.IsLockedOutAsync(user)).ReturnsAsync(false);
        _userManagerMock.Setup(m => m.CheckPasswordAsync(user, "Organiser@123!")).ReturnsAsync(true);
        _userManagerMock.Setup(m => m.ResetAccessFailedCountAsync(user)).ReturnsAsync(IdentityResult.Success);
        _userManagerMock.Setup(m => m.GetRolesAsync(user)).ReturnsAsync([AppRoles.Organiser]);

        var result = await _sut.LoginAsync(new LoginRequestDto("priya@xyzevents.com", "Organiser@123!"));

        result.AccessToken.Should().Be("jwt-access-token");
        result.User.Email.Should().Be("priya@xyzevents.com");
        result.User.Roles.Should().Contain(AppRoles.Organiser);
    }

    [Fact]
    public async Task ResetPasswordAsync_WhenSucceeded_RevokesAllActiveRefreshTokens()
    {
        var user = new ApplicationUser { Id = "u1", Email = "user@xyzevents.com", IsActive = true };
        var activeToken = new RefreshToken { Id = 10, UserId = "u1", Token = "old-refresh", ExpiresAtUtc = DateTime.UtcNow.AddDays(5) };

        _userManagerMock.Setup(m => m.FindByEmailAsync("user@xyzevents.com")).ReturnsAsync(user);
        _userManagerMock.Setup(m => m.ResetPasswordAsync(user, "reset-tok", "NewPass@123!"))
            .ReturnsAsync(IdentityResult.Success);
        _userManagerMock.Setup(m => m.UpdateAsync(user)).ReturnsAsync(IdentityResult.Success);
        _refreshRepoMock.Setup(r => r.FindAsync(
                It.IsAny<System.Linq.Expressions.Expression<Func<RefreshToken, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([activeToken]);

        await _sut.ResetPasswordAsync(new ResetPasswordRequestDto("user@xyzevents.com", "reset-tok", "NewPass@123!"));

        activeToken.RevokedAtUtc.Should().NotBeNull();
        _refreshRepoMock.Verify(r => r.Update(activeToken), Times.Once);
    }
}

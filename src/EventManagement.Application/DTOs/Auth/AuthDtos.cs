namespace EventManagement.Application.DTOs.Auth;

public sealed record RegisterRequestDto(
    string FullName,
    string Email,
    string Password,
    string? PhoneNumber = null,
    string? Department = null,
    string? JobTitle = null);

public sealed record LoginRequestDto(
    string Email,
    string Password);

public sealed record RefreshTokenRequestDto(
    string RefreshToken);

public sealed record ForgotPasswordRequestDto(
    string Email);

public sealed record ForgotPasswordResponseDto(
    string Message,
    string? ResetToken = null);

public sealed record ResetPasswordRequestDto(
    string Email,
    string Token,
    string NewPassword);

public sealed record UpdateProfileRequestDto(
    string FullName,
    string? PhoneNumber = null,
    string? Department = null,
    string? JobTitle = null);

public sealed record ChangePasswordRequestDto(
    string CurrentPassword,
    string NewPassword);

public sealed record UserProfileDto(
    string Id,
    string FullName,
    string Email,
    string? PhoneNumber,
    string? Department,
    string? JobTitle,
    IReadOnlyList<string> Roles,
    bool IsActive,
    DateTime CreatedAtUtc);

public sealed record AuthResponseDto(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAtUtc,
    UserProfileDto User);

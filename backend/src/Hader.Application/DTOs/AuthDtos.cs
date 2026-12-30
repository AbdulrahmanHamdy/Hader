using Hader.Domain.Enums;

namespace Hader.Application.DTOs;

public sealed record LoginRequest(string Email, string Password);

public sealed record RecoveryLoginRequest(string Email, string Password, string RecoveryCode);

public sealed record LoginResponse(
    string NextStep,
    string? OnboardingToken = null,
    Guid? ChallengeId = null,
    string? Nonce = null,
    DateTime? ExpiresAtUtc = null,
    Guid? DeviceId = null);

public sealed record ChangePasswordRequest(string? CurrentPassword, string NewPassword);

public sealed record ChangePasswordResponse(
    string NextStep,
    string? OnboardingToken = null);

public sealed record RegisterDeviceRequest(
    string PublicKey,
    DevicePlatform Platform,
    string Model);

public sealed record RegisterDeviceResponse(
    Guid DeviceId,
    Guid ChallengeId,
    string Nonce,
    DateTime ExpiresAtUtc);

public sealed record CreateChallengeRequest(
    string? Email,
    ChallengePurpose Purpose);

public sealed record ChallengeResponse(
    Guid ChallengeId,
    string Nonce,
    DateTime ExpiresAtUtc);

public sealed record VerifyChallengeRequest(
    Guid ChallengeId,
    string Signature);

public sealed record AuthTokenResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTime RefreshTokenExpiresAtUtc,
    CurrentUserDto User);

public sealed record RefreshTokenRequest(string RefreshToken);

public sealed record LogoutRequest(string? RefreshToken);

public sealed record CurrentUserDto(
    Guid Id,
    string FullName,
    string Email,
    string? Phone,
    UserRole Role,
    string? JobTitle,
    Guid? DeviceId,
    Guid? CompanyId = null,
    string? CompanyName = null,
    AdminTier? AdminTier = null,
    Guid? WebSessionId = null);

public sealed record WebLoginResponse(
    string NextStep,
    string? OnboardingToken = null,
    AuthTokenResponse? Session = null);

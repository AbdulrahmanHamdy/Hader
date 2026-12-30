using System.Security.Cryptography;
using Hader.Application.Common;
using Hader.Application.DTOs;
using Hader.Application.Interfaces;
using Hader.Domain.Common;
using Hader.Domain.Entities;
using Hader.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Hader.Application.Services;

public sealed class AuthService
{
    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan ChallengeLifetime = TimeSpan.FromMinutes(2);

    private readonly IHaderDbContext _db;
    private readonly IDateTimeProvider _clock;
    private readonly IPasswordService _passwords;
    private readonly IJwtTokenService _jwt;
    private readonly ISignatureVerifier _signatures;
    private readonly IAuditLogger _audit;
    private readonly IRevocationCache _revocationCache;
    private readonly JwtOptions _jwtOptions;

    public AuthService(
        IHaderDbContext db,
        IDateTimeProvider clock,
        IPasswordService passwords,
        IJwtTokenService jwt,
        ISignatureVerifier signatures,
        IAuditLogger audit,
        IRevocationCache revocationCache,
        IOptions<JwtOptions> jwtOptions)
    {
        _db = db;
        _clock = clock;
        _passwords = passwords;
        _jwt = jwt;
        _signatures = signatures;
        _audit = audit;
        _revocationCache = revocationCache;
        _jwtOptions = jwtOptions.Value;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, string? ipAddress, CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var email = NormalizeEmail(request.Email);

        var user = await _db.Users
            .Include(u => u.Company)
            .Include(u => u.Devices.Where(d => d.IsActive))
            .FirstOrDefaultAsync(u => u.Email == email, ct);

        if (user is null)
        {
            throw AppException.Unauthorized(ErrorCodes.InvalidCredentials, "Invalid email or password.");
        }

        EnsureNotLockedOut(user, now);

        if (!_passwords.VerifyPassword(user, user.PasswordHash, request.Password))
        {
            await RegisterFailedAttemptAsync(user, now, ipAddress, "LOGIN_FAILED", ct);
            throw AppException.Unauthorized(ErrorCodes.InvalidCredentials, "Invalid email or password.");
        }

        if (user.Role == UserRole.PlatformSuperAdmin)
        {
            throw AppException.Forbidden(ErrorCodes.WebOnlyRole, "Platform Super Admin accounts must sign in through the web portal.");
        }

        if (!user.IsActive)
        {
            throw AppException.Forbidden(ErrorCodes.AccountInactive, "Account is deactivated.");
        }

        EnsureCompanyActive(user.Company);

        await ResetFailedAttemptsIfNeededAsync(user, ct);

        if (user.MustChangePassword)
        {
            var (onboardingToken, _) = _jwt.CreateOnboardingToken(user, TokenScopes.OnboardingChangePassword);
            return new LoginResponse("CHANGE_PASSWORD", OnboardingToken: onboardingToken);
        }

        var activeDevice = user.Devices.FirstOrDefault(d => d.IsActive);
        if (activeDevice is null)
        {
            var (onboardingToken, _) = _jwt.CreateOnboardingToken(user, TokenScopes.OnboardingRegisterDevice);
            return new LoginResponse("REGISTER_DEVICE", OnboardingToken: onboardingToken);
        }

        var companyId = user.CompanyId
            ?? throw AppException.Forbidden(ErrorCodes.Forbidden, "User is not assigned to a company.");
        var challenge = await CreateChallengeEntityAsync(companyId, user.Id, activeDevice.Id, ChallengePurpose.Login, now, ct);
        return new LoginResponse(
            "BIOMETRIC_CHALLENGE",
            ChallengeId: challenge.Id,
            Nonce: challenge.Nonce,
            ExpiresAtUtc: challenge.ExpiresAtUtc,
            DeviceId: activeDevice.Id);
    }

    public async Task<LoginResponse> RecoveryLoginAsync(RecoveryLoginRequest request, string? ipAddress, CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var email = NormalizeEmail(request.Email);

        var user = await _db.Users
            .Include(u => u.Company)
            .Include(u => u.RecoveryCodes.Where(rc => rc.UsedAtUtc == null))
            .Include(u => u.Devices.Where(d => d.IsActive))
            .FirstOrDefaultAsync(u => u.Email == email, ct);

        if (user is null)
        {
            throw AppException.Unauthorized(ErrorCodes.InvalidCredentials, "Invalid credentials or recovery code.");
        }

        EnsureNotLockedOut(user, now);

        if (user.Role != UserRole.Admin)
        {
            throw AppException.Forbidden(ErrorCodes.RecoveryNotAllowed, "Recovery codes are only available for Company Admin accounts.");
        }

        if (!user.IsActive)
        {
            throw AppException.Forbidden(ErrorCodes.AccountInactive, "Account is deactivated.");
        }

        EnsureCompanyActive(user.Company);

        if (!_passwords.VerifyPassword(user, user.PasswordHash, request.Password))
        {
            await RegisterFailedAttemptAsync(user, now, ipAddress, "RECOVERY_FAILED_PASSWORD", ct);
            throw AppException.Unauthorized(ErrorCodes.InvalidCredentials, "Invalid credentials or recovery code.");
        }

        var normalizedCode = request.RecoveryCode.Trim().ToUpperInvariant();
        var matchedCode = user.RecoveryCodes.FirstOrDefault(rc => _passwords.VerifyPassword(user, rc.CodeHash, normalizedCode));
        if (matchedCode is null)
        {
            await RegisterFailedAttemptAsync(user, now, ipAddress, "RECOVERY_FAILED_CODE", ct);
            throw AppException.Unauthorized(ErrorCodes.InvalidRecoveryCode, "Invalid or already used recovery code.");
        }

        matchedCode.UsedAtUtc = now;
        user.AccessFailedCount = 0;
        user.LockoutEndUtc = null;

        foreach (var device in user.Devices.Where(d => d.IsActive))
        {
            device.IsActive = false;
            device.RevokedAtUtc = now;
        }

        await RevokeAllUserSessionsAsync(user.Id, now, ct);
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(user.Id, "ADMIN_RECOVERY_USED", "User", user.Id.ToString(), null, new { matchedCode.Id }, ipAddress, ct, user.CompanyId);

        if (user.MustChangePassword)
        {
            var (pwdToken, _) = _jwt.CreateOnboardingToken(user, TokenScopes.OnboardingChangePassword);
            return new LoginResponse("CHANGE_PASSWORD", OnboardingToken: pwdToken);
        }

        var (deviceToken, _) = _jwt.CreateOnboardingToken(user, TokenScopes.OnboardingRegisterDevice);
        return new LoginResponse("REGISTER_DEVICE", OnboardingToken: deviceToken);
    }

    public Task<ChangePasswordResponse> ChangePasswordAsync(
        Guid userId,
        bool isOnboardingScope,
        ChangePasswordRequest request,
        string? ipAddress,
        CancellationToken ct) =>
        ChangePasswordInternalAsync(userId, isOnboardingScope, isWebSession: false, request, ipAddress, ct);

    public Task<ChangePasswordResponse> ChangeWebPasswordAsync(
        Guid userId,
        bool isOnboardingScope,
        ChangePasswordRequest request,
        string? ipAddress,
        CancellationToken ct) =>
        ChangePasswordInternalAsync(userId, isOnboardingScope, isWebSession: true, request, ipAddress, ct);

    private async Task<ChangePasswordResponse> ChangePasswordInternalAsync(
        Guid userId,
        bool isOnboardingScope,
        bool isWebSession,
        ChangePasswordRequest request,
        string? ipAddress,
        CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var user = await _db.Users
            .Include(u => u.Company)
            .Include(u => u.Devices.Where(d => d.IsActive))
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw AppException.NotFound("User not found.");

        if (!user.IsActive)
        {
            throw AppException.Forbidden(ErrorCodes.AccountInactive, "Account is deactivated.");
        }

        if (user.CompanyId.HasValue)
        {
            EnsureCompanyActive(user.Company);
        }

        if (!isOnboardingScope)
        {
            if (string.IsNullOrWhiteSpace(request.CurrentPassword) ||
                !_passwords.VerifyPassword(user, user.PasswordHash, request.CurrentPassword))
            {
                throw AppException.Unauthorized(ErrorCodes.InvalidCredentials, "Current password is incorrect.");
            }
        }

        if (_passwords.VerifyPassword(user, user.PasswordHash, request.NewPassword))
        {
            throw AppException.BadRequest(ErrorCodes.ValidationError, "New password must differ from the current password.");
        }

        user.PasswordHash = _passwords.HashPassword(user, request.NewPassword);
        user.MustChangePassword = false;
        user.UpdatedAtUtc = now;

        await RevokeAllUserSessionsAsync(user.Id, now, ct);
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(user.Id, "PASSWORD_CHANGED", "User", user.Id.ToString(), null, new { isOnboardingScope, isWebSession }, ipAddress, ct, user.CompanyId);

        if (!isWebSession && user.Role != UserRole.PlatformSuperAdmin && !user.Devices.Any(d => d.IsActive))
        {
            var (onboardingToken, _) = _jwt.CreateOnboardingToken(user, TokenScopes.OnboardingRegisterDevice);
            return new ChangePasswordResponse("REGISTER_DEVICE", onboardingToken);
        }

        return new ChangePasswordResponse("DONE");
    }

    public async Task<RegisterDeviceResponse> RegisterDeviceAsync(
        Guid userId,
        RegisterDeviceRequest request,
        string? ipAddress,
        CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var user = await _db.Users
            .Include(u => u.Company)
            .Include(u => u.Devices.Where(d => d.IsActive))
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw AppException.NotFound("User not found.");

        if (user.Role == UserRole.PlatformSuperAdmin)
        {
            throw AppException.Forbidden(ErrorCodes.WebOnlyRole, "Platform Super Admin accounts do not use mobile devices.");
        }

        if (!user.IsActive)
        {
            throw AppException.Forbidden(ErrorCodes.AccountInactive, "Account is deactivated.");
        }

        EnsureCompanyActive(user.Company);

        var companyId = user.CompanyId
            ?? throw AppException.Forbidden(ErrorCodes.Forbidden, "User is not assigned to a company.");

        if (user.MustChangePassword)
        {
            throw AppException.Forbidden(ErrorCodes.PasswordChangeRequired, "Password change must be completed first.");
        }

        if (user.Devices.Any(d => d.IsActive))
        {
            throw AppException.Conflict(ErrorCodes.DeviceAlreadyRegistered, "An active device is already registered. Ask an Admin to reset it.");
        }

        ValidateSpkiPublicKey(request.PublicKey);

        // Clean up any abandoned unverified pending device registrations
        var stalePending = await _db.Devices
            .Where(d => d.UserId == userId && !d.IsActive && d.RevokedAtUtc == null)
            .ToListAsync(ct);

        foreach (var pending in stalePending)
        {
            pending.RevokedAtUtc = now;
        }

        var device = new Device
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            UserId = userId,
            PublicKey = request.PublicKey.Trim(),
            KeyAlgorithm = "ECDSA_P256_SHA256",
            Platform = request.Platform,
            Model = request.Model.Trim(),
            IsActive = false,
            RegisteredAtUtc = now
        };

        _db.Devices.Add(device);
        await _db.SaveChangesAsync(ct);

        var challenge = await CreateChallengeEntityAsync(companyId, userId, device.Id, ChallengePurpose.DeviceRegistration, now, ct);

        await _audit.LogAsync(
            userId,
            "DEVICE_REGISTRATION_STARTED",
            "Device",
            device.Id.ToString(),
            null,
            new { device.Platform, device.Model },
            ipAddress,
            ct,
            companyId);

        return new RegisterDeviceResponse(device.Id, challenge.Id, challenge.Nonce, challenge.ExpiresAtUtc);
    }

    public async Task<ChallengeResponse> CreateChallengeAsync(
        CreateChallengeRequest request,
        Guid? authenticatedUserId,
        Guid? authenticatedDeviceId,
        CancellationToken ct)
    {
        var now = _clock.UtcNow;

        if (request.Purpose == ChallengePurpose.DeviceRegistration)
        {
            throw AppException.BadRequest(ErrorCodes.ValidationError, "Device registration challenges are created via register-device.");
        }

        if (request.Purpose == ChallengePurpose.Login)
        {
            if (string.IsNullOrWhiteSpace(request.Email))
            {
                throw AppException.BadRequest(ErrorCodes.ValidationError, "Email is required for login challenges.");
            }

            var email = NormalizeEmail(request.Email);
            var user = await _db.Users
                .Include(u => u.Company)
                .Include(u => u.Devices.Where(d => d.IsActive))
                .FirstOrDefaultAsync(u => u.Email == email, ct);

            if (user is null || !user.IsActive || user.MustChangePassword || user.Role == UserRole.PlatformSuperAdmin)
            {
                throw AppException.Unauthorized(ErrorCodes.DeviceNotRegistered, "Account is not eligible for biometric login.");
            }

            EnsureCompanyActive(user.Company);
            EnsureNotLockedOut(user, now);

            var device = user.Devices.FirstOrDefault(d => d.IsActive)
                ?? throw AppException.Forbidden(ErrorCodes.DeviceNotRegistered, "No active device registered.");

            var companyId = user.CompanyId
                ?? throw AppException.Forbidden(ErrorCodes.Forbidden, "User is not assigned to a company.");
            var challenge = await CreateChallengeEntityAsync(companyId, user.Id, device.Id, ChallengePurpose.Login, now, ct);
            return new ChallengeResponse(challenge.Id, challenge.Nonce, challenge.ExpiresAtUtc);
        }

        // CheckIn / CheckOut require an authenticated user + active device
        if (!authenticatedUserId.HasValue || !authenticatedDeviceId.HasValue)
        {
            throw AppException.Unauthorized(ErrorCodes.Unauthorized, "Authentication required.");
        }

        var isActiveSession = await _revocationCache.IsSessionActiveAsync(authenticatedUserId.Value, authenticatedDeviceId.Value, ct);
        if (!isActiveSession)
        {
            throw AppException.Unauthorized(ErrorCodes.DeviceRevoked, "User or device is no longer active.");
        }

        var authUser = await _db.Users
            .AsNoTracking()
            .Include(u => u.Company)
            .FirstOrDefaultAsync(u => u.Id == authenticatedUserId.Value, ct)
            ?? throw AppException.Unauthorized(ErrorCodes.Unauthorized, "Authentication required.");

        EnsureCompanyActive(authUser.Company);
        var authCompanyId = authUser.CompanyId
            ?? throw AppException.Forbidden(ErrorCodes.Forbidden, "User is not assigned to a company.");

        var attendanceChallenge = await CreateChallengeEntityAsync(
            authCompanyId,
            authenticatedUserId.Value,
            authenticatedDeviceId.Value,
            request.Purpose,
            now,
            ct);

        return new ChallengeResponse(attendanceChallenge.Id, attendanceChallenge.Nonce, attendanceChallenge.ExpiresAtUtc);
    }

    public async Task<AuthTokenResponse> VerifyChallengeAsync(
        VerifyChallengeRequest request,
        bool isRegistrationOnboarding,
        Guid? onboardingUserId,
        string? ipAddress,
        CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var challenge = await _db.AuthChallenges
            .Include(c => c.User)
            .ThenInclude(u => u.Company)
            .Include(c => c.Device)
            .FirstOrDefaultAsync(c => c.Id == request.ChallengeId, ct)
            ?? throw AppException.Unauthorized(ErrorCodes.ChallengeNotFound, "Challenge not found.");

        if (challenge.Purpose is not (ChallengePurpose.Login or ChallengePurpose.DeviceRegistration))
        {
            throw AppException.BadRequest(ErrorCodes.ChallengePurposeMismatch, "Challenge purpose is invalid for authentication.");
        }

        if (challenge.Purpose == ChallengePurpose.DeviceRegistration &&
            (!isRegistrationOnboarding || onboardingUserId != challenge.UserId))
        {
            throw AppException.Forbidden(ErrorCodes.Forbidden, "Device registration token required.");
        }

        if (challenge.UsedAtUtc.HasValue)
        {
            throw AppException.Conflict(ErrorCodes.ChallengeAlreadyUsed, "Challenge has already been used.");
        }

        if (challenge.ExpiresAtUtc <= now)
        {
            throw AppException.Unauthorized(ErrorCodes.ChallengeExpired, "Challenge has expired.");
        }

        var user = challenge.User;
        var device = challenge.Device;

        if (!user.IsActive)
        {
            throw AppException.Forbidden(ErrorCodes.AccountInactive, "Account is deactivated.");
        }

        EnsureCompanyActive(user.Company);
        EnsureNotLockedOut(user, now);

        if (challenge.Purpose == ChallengePurpose.Login && !device.IsActive)
        {
            throw AppException.Unauthorized(ErrorCodes.DeviceRevoked, "Registered device has been revoked.");
        }

        // Consume atomically BEFORE accepting signature to guarantee single-use under race conditions.
        var consumed = await _db.TryConsumeChallengeAsync(challenge.Id, user.Id, device.Id, now, ct);
        if (!consumed)
        {
            throw AppException.Conflict(ErrorCodes.ChallengeAlreadyUsed, "Challenge has already been used or expired.");
        }

        if (!_signatures.VerifyEcdsaP256Sha256(device.PublicKey, challenge.Nonce, request.Signature))
        {
            await RegisterFailedAttemptAsync(user, now, ipAddress, "BIOMETRIC_SIGNATURE_INVALID", ct);
            throw AppException.Unauthorized(ErrorCodes.InvalidSignature, "Biometric signature verification failed.");
        }

        user.AccessFailedCount = 0;
        user.LockoutEndUtc = null;

        if (challenge.Purpose == ChallengePurpose.DeviceRegistration)
        {
            var hasAnotherActive = await _db.Devices
                .AnyAsync(d => d.UserId == user.Id && d.IsActive && d.Id != device.Id, ct);
            if (hasAnotherActive)
            {
                throw AppException.Conflict(ErrorCodes.DeviceAlreadyRegistered, "Another active device is already registered.");
            }

            device.IsActive = true;
            device.RegisteredAtUtc = now;

            await _audit.LogAsync(
                user.Id,
                "DEVICE_REGISTERED",
                "Device",
                device.Id.ToString(),
                null,
                new { device.Platform, device.Model },
                ipAddress,
                ct,
                user.CompanyId);
        }

        var (accessToken, accessExp) = _jwt.CreateAccessToken(user, device.Id);
        var (refreshRaw, refreshExp) = await IssueRefreshTokenAsync(user.CompanyId, user.Id, device.Id, webSessionId: null, Guid.NewGuid(), now, ct);

        await _db.SaveChangesAsync(ct);
        _revocationCache.InvalidateUser(user.Id);

        await _audit.LogAsync(
            user.Id,
            "LOGIN_VERIFIED",
            "User",
            user.Id.ToString(),
            null,
            new { device.Id, challenge.Purpose },
            ipAddress,
            ct,
            user.CompanyId);

        return new AuthTokenResponse(
            accessToken,
            accessExp,
            refreshRaw,
            refreshExp,
            MapCurrentUser(user, deviceId: device.Id, webSessionId: null));
    }

    public async Task<AuthTokenResponse> RefreshAsync(RefreshTokenRequest request, string? ipAddress, CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var hash = _jwt.HashToken(request.RefreshToken);

        var existing = await _db.RefreshTokens
            .Include(t => t.User)
            .ThenInclude(u => u.Company)
            .Include(t => t.Device)
            .FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

        if (existing is null || !existing.DeviceId.HasValue || existing.Device is null)
        {
            throw AppException.Unauthorized(ErrorCodes.InvalidRefreshToken, "Invalid refresh token.");
        }

        if (existing.RevokedAtUtc.HasValue || existing.ReplacedById.HasValue)
        {
            // Token reuse detected -> revoke entire token family immediately.
            var familyTokens = await _db.RefreshTokens
                .Where(t => t.FamilyId == existing.FamilyId && t.RevokedAtUtc == null)
                .ToListAsync(ct);

            foreach (var ft in familyTokens)
            {
                ft.RevokedAtUtc = now;
            }

            await _db.SaveChangesAsync(ct);
            _revocationCache.InvalidateUser(existing.UserId);

            await _audit.LogAsync(
                existing.UserId,
                "TOKEN_REUSE_DETECTED",
                "RefreshToken",
                existing.FamilyId.ToString(),
                null,
                new { RevokedCount = familyTokens.Count },
                ipAddress,
                ct,
                existing.User.CompanyId);

            throw AppException.Unauthorized(ErrorCodes.TokenReuseDetected, "Refresh token reuse detected. Session revoked.");
        }

        if (existing.ExpiresAtUtc <= now)
        {
            throw AppException.Unauthorized(ErrorCodes.InvalidRefreshToken, "Refresh token has expired.");
        }

        if (!existing.User.IsActive)
        {
            throw AppException.Forbidden(ErrorCodes.AccountInactive, "Account is deactivated.");
        }

        EnsureCompanyActive(existing.User.Company);

        if (!existing.Device.IsActive)
        {
            throw AppException.Unauthorized(ErrorCodes.DeviceRevoked, "Registered device has been revoked.");
        }

        var (newRefreshRaw, newRefreshExp, newEntity) = CreateRefreshTokenEntity(
            existing.User.CompanyId,
            existing.UserId,
            existing.DeviceId,
            webSessionId: null,
            existing.FamilyId,
            now);

        _db.RefreshTokens.Add(newEntity);
        existing.RevokedAtUtc = now;
        existing.ReplacedById = newEntity.Id;

        var (accessToken, accessExp) = _jwt.CreateAccessToken(existing.User, existing.DeviceId.Value);
        await _db.SaveChangesAsync(ct);

        return new AuthTokenResponse(
            accessToken,
            accessExp,
            newRefreshRaw,
            newRefreshExp,
            MapCurrentUser(existing.User, deviceId: existing.DeviceId, webSessionId: null));
    }

    public async Task LogoutAsync(Guid userId, Guid deviceId, LogoutRequest request, string? ipAddress, CancellationToken ct)
    {
        var now = _clock.UtcNow;

        if (!string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            var hash = _jwt.HashToken(request.RefreshToken);
            var token = await _db.RefreshTokens
                .FirstOrDefaultAsync(t => t.TokenHash == hash && t.UserId == userId, ct);

            if (token is not null && !token.RevokedAtUtc.HasValue)
            {
                token.RevokedAtUtc = now;
            }
        }
        else
        {
            var tokens = await _db.RefreshTokens
                .Where(t => t.UserId == userId && t.DeviceId == deviceId && t.RevokedAtUtc == null)
                .ToListAsync(ct);

            foreach (var t in tokens)
            {
                t.RevokedAtUtc = now;
            }
        }

        var deviceTokens = await _db.PushTokens
            .Where(t => t.UserId == userId && t.DeviceId == deviceId)
            .ToListAsync(ct);
        if (deviceTokens.Count > 0)
        {
            _db.PushTokens.RemoveRange(deviceTokens);
        }

        var companyId = await _db.Users.AsNoTracking().Where(u => u.Id == userId).Select(u => u.CompanyId).FirstOrDefaultAsync(ct);
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync(userId, "LOGOUT", "User", userId.ToString(), null, null, ipAddress, ct, companyId);
    }

    public async Task<WebLoginResponse> WebLoginAsync(
        LoginRequest request,
        string? userAgent,
        string? ipAddress,
        CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var email = NormalizeEmail(request.Email);

        var user = await _db.Users
            .Include(u => u.Company)
            .FirstOrDefaultAsync(u => u.Email == email, ct);

        if (user is null)
        {
            throw AppException.Unauthorized(ErrorCodes.InvalidCredentials, "Invalid email or password.");
        }

        EnsureNotLockedOut(user, now);

        if (!_passwords.VerifyPassword(user, user.PasswordHash, request.Password))
        {
            await RegisterFailedAttemptAsync(user, now, ipAddress, "WEB_LOGIN_FAILED", ct);
            throw AppException.Unauthorized(ErrorCodes.InvalidCredentials, "Invalid email or password.");
        }

        if (user.Role == UserRole.Employee)
        {
            throw AppException.Forbidden(ErrorCodes.MobileOnlyRole, "Employee accounts must use the Hader mobile application.");
        }

        if (!user.IsActive)
        {
            throw AppException.Forbidden(ErrorCodes.AccountInactive, "Account is deactivated.");
        }

        if (user.Role == UserRole.Admin)
        {
            EnsureCompanyActive(user.Company);
        }

        await ResetFailedAttemptsIfNeededAsync(user, ct);

        if (user.MustChangePassword)
        {
            var (onboardingToken, _) = _jwt.CreateOnboardingToken(user, TokenScopes.OnboardingChangePassword);
            return new WebLoginResponse("CHANGE_PASSWORD", OnboardingToken: onboardingToken);
        }

        var session = new WebSession
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            CompanyId = user.CompanyId,
            UserAgent = string.IsNullOrWhiteSpace(userAgent) ? null : userAgent.Trim()[..Math.Min(userAgent.Trim().Length, 300)],
            IpAddress = ipAddress,
            IsActive = true,
            CreatedAtUtc = now
        };
        _db.WebSessions.Add(session);

        var (accessToken, accessExp) = _jwt.CreateWebAccessToken(user, session.Id);
        var (refreshRaw, refreshExp) = await IssueRefreshTokenAsync(user.CompanyId, user.Id, deviceId: null, session.Id, Guid.NewGuid(), now, ct);

        await _db.SaveChangesAsync(ct);
        _revocationCache.InvalidateUser(user.Id);

        await _audit.LogAsync(
            user.Id,
            "WEB_LOGIN",
            "User",
            user.Id.ToString(),
            null,
            new { session.Id, user.Role },
            ipAddress,
            ct,
            user.CompanyId);

        var tokenResponse = new AuthTokenResponse(
            accessToken,
            accessExp,
            refreshRaw,
            refreshExp,
            MapCurrentUser(user, deviceId: null, webSessionId: session.Id));

        return new WebLoginResponse("AUTHENTICATED", Session: tokenResponse);
    }

    public async Task<AuthTokenResponse> WebRefreshAsync(RefreshTokenRequest request, string? ipAddress, CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var hash = _jwt.HashToken(request.RefreshToken);

        var existing = await _db.RefreshTokens
            .Include(t => t.User)
            .ThenInclude(u => u.Company)
            .Include(t => t.WebSession)
            .FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

        if (existing is null || !existing.WebSessionId.HasValue || existing.WebSession is null)
        {
            throw AppException.Unauthorized(ErrorCodes.InvalidRefreshToken, "Invalid refresh token.");
        }

        if (existing.RevokedAtUtc.HasValue || existing.ReplacedById.HasValue)
        {
            var familyTokens = await _db.RefreshTokens
                .Where(t => t.FamilyId == existing.FamilyId && t.RevokedAtUtc == null)
                .ToListAsync(ct);

            foreach (var ft in familyTokens)
            {
                ft.RevokedAtUtc = now;
            }

            existing.WebSession.IsActive = false;
            existing.WebSession.RevokedAtUtc = now;

            await _db.SaveChangesAsync(ct);
            _revocationCache.InvalidateUser(existing.UserId);

            await _audit.LogAsync(
                existing.UserId,
                "WEB_TOKEN_REUSE_DETECTED",
                "RefreshToken",
                existing.FamilyId.ToString(),
                null,
                new { RevokedCount = familyTokens.Count },
                ipAddress,
                ct,
                existing.User.CompanyId);

            throw AppException.Unauthorized(ErrorCodes.TokenReuseDetected, "Refresh token reuse detected. Session revoked.");
        }

        if (existing.ExpiresAtUtc <= now)
        {
            throw AppException.Unauthorized(ErrorCodes.InvalidRefreshToken, "Refresh token has expired.");
        }

        if (!existing.User.IsActive)
        {
            throw AppException.Forbidden(ErrorCodes.AccountInactive, "Account is deactivated.");
        }

        if (existing.User.Role == UserRole.Admin)
        {
            EnsureCompanyActive(existing.User.Company);
        }

        if (!existing.WebSession.IsActive)
        {
            throw AppException.Unauthorized(ErrorCodes.Unauthorized, "Web session has been revoked.");
        }

        var (newRefreshRaw, newRefreshExp, newEntity) = CreateRefreshTokenEntity(
            existing.User.CompanyId,
            existing.UserId,
            deviceId: null,
            existing.WebSessionId,
            existing.FamilyId,
            now);

        _db.RefreshTokens.Add(newEntity);
        existing.RevokedAtUtc = now;
        existing.ReplacedById = newEntity.Id;

        var (accessToken, accessExp) = _jwt.CreateWebAccessToken(existing.User, existing.WebSessionId.Value);
        await _db.SaveChangesAsync(ct);

        return new AuthTokenResponse(
            accessToken,
            accessExp,
            newRefreshRaw,
            newRefreshExp,
            MapCurrentUser(existing.User, deviceId: null, webSessionId: existing.WebSessionId));
    }

    public async Task WebLogoutAsync(Guid userId, Guid webSessionId, LogoutRequest? request, string? ipAddress, CancellationToken ct)
    {
        var now = _clock.UtcNow;

        var session = await _db.WebSessions
            .FirstOrDefaultAsync(s => s.Id == webSessionId && s.UserId == userId, ct);

        if (session is not null && session.IsActive)
        {
            session.IsActive = false;
            session.RevokedAtUtc = now;
        }

        var tokens = await _db.RefreshTokens
            .Where(t => t.UserId == userId && t.WebSessionId == webSessionId && t.RevokedAtUtc == null)
            .ToListAsync(ct);

        foreach (var t in tokens)
        {
            t.RevokedAtUtc = now;
        }

        if (!string.IsNullOrWhiteSpace(request?.RefreshToken))
        {
            var hash = _jwt.HashToken(request.RefreshToken);
            var matched = await _db.RefreshTokens
                .FirstOrDefaultAsync(t => t.TokenHash == hash && t.UserId == userId && t.RevokedAtUtc == null, ct);
            if (matched is not null)
            {
                matched.RevokedAtUtc = now;
            }
        }

        var companyId = await _db.Users.AsNoTracking().Where(u => u.Id == userId).Select(u => u.CompanyId).FirstOrDefaultAsync(ct);
        await _db.SaveChangesAsync(ct);
        _revocationCache.InvalidateUser(userId);
        await _audit.LogAsync(userId, "WEB_LOGOUT", "WebSession", webSessionId.ToString(), null, null, ipAddress, ct, companyId);
    }

    /// <summary>
    /// Verifies and atomically consumes a CheckIn or CheckOut challenge.
    /// </summary>
    public async Task<Device> VerifyAndConsumeAttendanceChallengeAsync(
        Guid userId,
        Guid deviceId,
        Guid challengeId,
        ChallengePurpose expectedPurpose,
        string signature,
        string? ipAddress,
        CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var challenge = await _db.AuthChallenges
            .Include(c => c.User)
            .ThenInclude(u => u.Company)
            .Include(c => c.Device)
            .FirstOrDefaultAsync(c => c.Id == challengeId && c.UserId == userId && c.DeviceId == deviceId, ct)
            ?? throw AppException.Unauthorized(ErrorCodes.ChallengeNotFound, "Challenge not found.");

        if (challenge.Purpose != expectedPurpose)
        {
            throw AppException.BadRequest(ErrorCodes.ChallengePurposeMismatch, "Challenge purpose does not match this action.");
        }

        if (challenge.UsedAtUtc.HasValue)
        {
            throw AppException.Conflict(ErrorCodes.ChallengeAlreadyUsed, "Challenge has already been used.");
        }

        if (challenge.ExpiresAtUtc <= now)
        {
            throw AppException.Unauthorized(ErrorCodes.ChallengeExpired, "Challenge has expired.");
        }

        if (!challenge.User.IsActive)
        {
            throw AppException.Forbidden(ErrorCodes.AccountInactive, "Account is deactivated.");
        }

        EnsureCompanyActive(challenge.User.Company);

        if (!challenge.Device.IsActive)
        {
            throw AppException.Unauthorized(ErrorCodes.DeviceRevoked, "Device is revoked.");
        }

        EnsureNotLockedOut(challenge.User, now);

        var consumed = await _db.TryConsumeChallengeAsync(challenge.Id, userId, deviceId, now, ct);
        if (!consumed)
        {
            throw AppException.Conflict(ErrorCodes.ChallengeAlreadyUsed, "Challenge has already been used or expired.");
        }

        if (!_signatures.VerifyEcdsaP256Sha256(challenge.Device.PublicKey, challenge.Nonce, signature))
        {
            await RegisterFailedAttemptAsync(challenge.User, now, ipAddress, "ATTENDANCE_SIGNATURE_INVALID", ct);
            throw AppException.Unauthorized(ErrorCodes.InvalidSignature, "Biometric signature verification failed.");
        }

        return challenge.Device;
    }

    private async Task<AuthChallenge> CreateChallengeEntityAsync(
        Guid companyId,
        Guid userId,
        Guid deviceId,
        ChallengePurpose purpose,
        DateTime now,
        CancellationToken ct)
    {
        var challenge = new AuthChallenge
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            UserId = userId,
            DeviceId = deviceId,
            Nonce = _jwt.GenerateSecureRandomToken(32),
            Purpose = purpose,
            CreatedAtUtc = now,
            ExpiresAtUtc = now.Add(ChallengeLifetime)
        };

        _db.AuthChallenges.Add(challenge);
        await _db.SaveChangesAsync(ct);
        return challenge;
    }

    private async Task<(string RawToken, DateTime ExpiresAtUtc)> IssueRefreshTokenAsync(
        Guid? companyId,
        Guid userId,
        Guid? deviceId,
        Guid? webSessionId,
        Guid familyId,
        DateTime now,
        CancellationToken ct)
    {
        var (raw, exp, entity) = CreateRefreshTokenEntity(companyId, userId, deviceId, webSessionId, familyId, now);
        _db.RefreshTokens.Add(entity);
        await Task.CompletedTask;
        return (raw, exp);
    }

    private (string RawToken, DateTime ExpiresAtUtc, RefreshToken Entity) CreateRefreshTokenEntity(
        Guid? companyId,
        Guid userId,
        Guid? deviceId,
        Guid? webSessionId,
        Guid familyId,
        DateTime now)
    {
        var raw = _jwt.GenerateSecureRandomToken(48);
        var exp = now.AddDays(_jwtOptions.RefreshTokenDays);
        var entity = new RefreshToken
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            UserId = userId,
            DeviceId = deviceId,
            WebSessionId = webSessionId,
            TokenHash = _jwt.HashToken(raw),
            FamilyId = familyId,
            CreatedAtUtc = now,
            ExpiresAtUtc = exp
        };
        return (raw, exp, entity);
    }

    private async Task RevokeAllUserSessionsAsync(Guid userId, DateTime now, CancellationToken ct)
    {
        var activeTokens = await _db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAtUtc == null)
            .ToListAsync(ct);

        foreach (var token in activeTokens)
        {
            token.RevokedAtUtc = now;
        }

        var activeWebSessions = await _db.WebSessions
            .Where(s => s.UserId == userId && s.IsActive)
            .ToListAsync(ct);

        foreach (var ws in activeWebSessions)
        {
            ws.IsActive = false;
            ws.RevokedAtUtc = now;
        }

        var unusedChallenges = await _db.AuthChallenges
            .Where(c => c.UserId == userId && c.UsedAtUtc == null && c.ExpiresAtUtc > now)
            .ToListAsync(ct);

        foreach (var ch in unusedChallenges)
        {
            ch.UsedAtUtc = now;
        }

        var pushTokens = await _db.PushTokens
            .Where(t => t.UserId == userId)
            .ToListAsync(ct);
        if (pushTokens.Count > 0)
        {
            _db.PushTokens.RemoveRange(pushTokens);
        }

        _revocationCache.InvalidateUser(userId);
    }

    private static void EnsureCompanyActive(Company? company)
    {
        if (company is null)
        {
            throw AppException.Forbidden(ErrorCodes.Forbidden, "Company context not found.");
        }

        switch (company.Status)
        {
            case CompanyStatus.Active:
                return;
            case CompanyStatus.Pending:
                throw AppException.Forbidden(ErrorCodes.CompanyPending, "Company registration is still pending approval.");
            case CompanyStatus.Suspended:
                throw AppException.Forbidden(ErrorCodes.CompanySuspended, "This company account is currently suspended.");
            case CompanyStatus.Deactivated:
                throw AppException.Forbidden(ErrorCodes.CompanyDeactivated, "This company account has been deactivated.");
            default:
                throw AppException.Forbidden(ErrorCodes.Forbidden, "Company account is not active.");
        }
    }

    private static CurrentUserDto MapCurrentUser(User user, Guid? deviceId, Guid? webSessionId)
    {
        return new CurrentUserDto(
            user.Id,
            user.FullName,
            user.Email,
            user.Phone,
            user.Role,
            user.JobTitle,
            deviceId,
            user.CompanyId,
            user.Company?.Name,
            user.AdminTier,
            webSessionId);
    }

    private static void EnsureNotLockedOut(User user, DateTime now)
    {
        if (user.LockoutEndUtc.HasValue && user.LockoutEndUtc.Value > now)
        {
            throw new AppException(423, ErrorCodes.AccountLocked, "Account is temporarily locked due to multiple failed attempts.");
        }
    }

    private async Task RegisterFailedAttemptAsync(User user, DateTime now, string? ipAddress, string auditAction, CancellationToken ct)
    {
        user.AccessFailedCount++;
        if (user.AccessFailedCount >= MaxFailedAttempts)
        {
            user.LockoutEndUtc = now.Add(LockoutDuration);
            user.AccessFailedCount = 0;
        }

        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync(user.Id, auditAction, "User", user.Id.ToString(), null, new { user.LockoutEndUtc }, ipAddress, ct, user.CompanyId);
    }

    private async Task ResetFailedAttemptsIfNeededAsync(User user, CancellationToken ct)
    {
        if (user.AccessFailedCount > 0 || user.LockoutEndUtc.HasValue)
        {
            user.AccessFailedCount = 0;
            user.LockoutEndUtc = null;
            await _db.SaveChangesAsync(ct);
        }
    }

    private static void ValidateSpkiPublicKey(string publicKeyBase64)
    {
        try
        {
            var bytes = Convert.FromBase64String(publicKeyBase64.Trim());
            using var ecdsa = ECDsa.Create();
            ecdsa.ImportSubjectPublicKeyInfo(bytes, out _);
            if (ecdsa.KeySize != 256)
            {
                throw AppException.BadRequest(ErrorCodes.ValidationError, "Public key must use ECDSA P-256.");
            }
        }
        catch (AppException)
        {
            throw;
        }
        catch
        {
            throw AppException.BadRequest(ErrorCodes.ValidationError, "Invalid ECDSA SPKI public key format.");
        }
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}

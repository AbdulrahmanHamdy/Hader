using Hader.Application.DTOs;
using Hader.Domain.Entities;
using Hader.Domain.Enums;

namespace Hader.Application.Interfaces;

public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}

public interface IPasswordService
{
    string HashPassword(User user, string password);
    bool VerifyPassword(User user, string passwordHash, string providedPassword);
}

public interface IJwtTokenService
{
    (string Token, DateTime ExpiresAtUtc) CreateAccessToken(User user, Guid deviceId);
    (string Token, DateTime ExpiresAtUtc) CreateWebAccessToken(User user, Guid webSessionId);
    (string Token, DateTime ExpiresAtUtc) CreateOnboardingToken(User user, string scope);
    string GenerateSecureRandomToken(int byteLength = 32);
    string HashToken(string rawValue);
}

public interface ISignatureVerifier
{
    bool VerifyEcdsaP256Sha256(string spkiPublicKeyBase64, string nonce, string derSignatureBase64);
}

public interface IAuditLogger
{
    Task LogAsync(
        Guid? actorId,
        string action,
        string entity,
        string? entityId,
        object? oldValue,
        object? newValue,
        string? ipAddress,
        CancellationToken cancellationToken = default,
        Guid? companyId = null);
}

public interface IExcelExportService
{
    byte[] ExportMonthlyReport(
        int year,
        int month,
        string companyName,
        IReadOnlyList<EmployeeMonthlyReportDto> rows);

    byte[] ExportPayrollRun(
        int year,
        int month,
        string companyName,
        IReadOnlyList<PayrollItemDto> items);
}

public interface IRevocationCache
{
    void InvalidateUser(Guid userId);
    void InvalidateCompany(Guid companyId);
    Task<bool> IsSessionActiveAsync(Guid userId, Guid deviceId, CancellationToken cancellationToken = default);
    Task<bool> IsWebSessionActiveAsync(Guid userId, Guid webSessionId, CancellationToken cancellationToken = default);
}

public sealed record StoredFileMetadata(
    string RelativePath,
    string SanitizedFileName,
    string ContentType);

public interface IPrivateFileStorage
{
    Task<StoredFileMetadata> SaveValidatedFileAsync(
        Stream content,
        string originalFileName,
        bool allowPdf,
        CancellationToken cancellationToken = default);

    Task<Stream?> OpenReadAsync(string relativePath, CancellationToken cancellationToken = default);
    Task DeleteAsync(string? relativePath, CancellationToken cancellationToken = default);
}

public sealed record PushSendResult(bool Succeeded, bool IsUnregistered);

public interface IPushNotificationSender
{
    Task<PushSendResult> SendAsync(
        string fcmToken,
        string title,
        string body,
        IReadOnlyDictionary<string, string>? data = null,
        CancellationToken cancellationToken = default);
}

public interface IEmailSender
{
    Task<bool> SendAsync(
        string toEmail,
        string subject,
        string plainTextBody,
        CancellationToken cancellationToken = default);
}

public static class TokenScopes
{
    public const string Access = "access";
    public const string OnboardingChangePassword = "onboarding:change_password";
    public const string OnboardingRegisterDevice = "onboarding:register_device";
}

public static class SessionTypes
{
    public const string Mobile = "mobile";
    public const string Web = "web";
}

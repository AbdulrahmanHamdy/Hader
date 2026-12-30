namespace Hader.Domain.Common;

/// <summary>
/// Stable machine-readable error codes returned inside ProblemDetails extensions
/// so mobile clients can localize errors cleanly in Arabic and English.
/// </summary>
public static class ErrorCodes
{
    public const string ValidationError = "VALIDATION_ERROR";
    public const string InvalidCredentials = "INVALID_CREDENTIALS";
    public const string AccountInactive = "ACCOUNT_INACTIVE";
    public const string AccountLocked = "ACCOUNT_LOCKED";
    public const string PasswordChangeRequired = "PASSWORD_CHANGE_REQUIRED";
    public const string DeviceNotRegistered = "DEVICE_NOT_REGISTERED";
    public const string DeviceRevoked = "DEVICE_REVOKED";
    public const string DeviceAlreadyRegistered = "DEVICE_ALREADY_REGISTERED";
    public const string ChallengeNotFound = "CHALLENGE_NOT_FOUND";
    public const string ChallengeExpired = "CHALLENGE_EXPIRED";
    public const string ChallengeAlreadyUsed = "CHALLENGE_ALREADY_USED";
    public const string ChallengePurposeMismatch = "CHALLENGE_PURPOSE_MISMATCH";
    public const string InvalidSignature = "INVALID_SIGNATURE";
    public const string InvalidRefreshToken = "INVALID_REFRESH_TOKEN";
    public const string TokenReuseDetected = "TOKEN_REUSE_DETECTED";
    public const string InvalidRecoveryCode = "INVALID_RECOVERY_CODE";
    public const string RecoveryNotAllowed = "RECOVERY_NOT_ALLOWED";
    public const string MockLocationDetected = "MOCK_LOCATION_DETECTED";
    public const string GpsAccuracyTooLow = "GPS_ACCURACY_TOO_LOW";
    public const string OutsideGeofence = "OUTSIDE_GEOFENCE";
    public const string AlreadyCheckedIn = "ALREADY_CHECKED_IN";
    public const string NotCheckedIn = "NOT_CHECKED_IN";
    public const string AlreadyCheckedOut = "ALREADY_CHECKED_OUT";
    public const string NotFound = "NOT_FOUND";
    public const string Conflict = "CONFLICT";
    public const string Forbidden = "FORBIDDEN";
    public const string Unauthorized = "UNAUTHORIZED";
    public const string RateLimitExceeded = "RATE_LIMIT_EXCEEDED";
    public const string OverlappingLeaveRequest = "OVERLAPPING_LEAVE_REQUEST";
    public const string InsufficientLeaveBalance = "INSUFFICIENT_LEAVE_BALANCE";
    public const string InvalidFileType = "INVALID_FILE_TYPE";
    public const string FileTooLarge = "FILE_TOO_LARGE";
    public const string ConcurrencyConflict = "CONCURRENCY_CONFLICT";
    public const string CorrectionWindowExpired = "CORRECTION_WINDOW_EXPIRED";
    public const string PendingCorrectionExists = "PENDING_CORRECTION_EXISTS";
    public const string CompanySuspended = "COMPANY_SUSPENDED";
    public const string CompanyDeactivated = "COMPANY_DEACTIVATED";
    public const string CompanyPending = "COMPANY_PENDING";
    public const string WebOnlyRole = "WEB_ONLY_ROLE";
    public const string MobileOnlyRole = "MOBILE_ONLY_ROLE";
    public const string AdminLimitReached = "ADMIN_LIMIT_REACHED";
    public const string DuplicateRegistrationRequest = "DUPLICATE_REGISTRATION_REQUEST";
    public const string EmailAlreadyInUse = "EMAIL_ALREADY_IN_USE";
    public const string InternalError = "INTERNAL_ERROR";
}

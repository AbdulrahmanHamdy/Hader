namespace Hader.Domain.Enums;

public enum UserRole
{
    Employee = 1,
    Admin = 2,
    PlatformSuperAdmin = 3
}

public enum CompanyStatus
{
    Pending = 1,
    Active = 2,
    Suspended = 3,
    Deactivated = 4
}

public enum AdminTier
{
    Primary = 1,
    Secondary = 2
}

public enum SessionType
{
    Mobile = 1,
    Web = 2
}

public enum RegistrationRequestStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3
}

public enum DevicePlatform
{
    Android = 1,
    iOS = 2
}

public enum ChallengePurpose
{
    Login = 1,
    DeviceRegistration = 2,
    CheckIn = 3,
    CheckOut = 4
}

public enum LeaveType
{
    AnnualLeave = 1,
    SickLeave = 2,
    UnpaidLeave = 3,
    LateArrivalPermission = 4,
    EarlyExitPermission = 5
}

public enum RequestStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3,
    Cancelled = 4
}

public enum NotificationType
{
    LeaveSubmitted = 1,
    LeaveReviewed = 2,
    CorrectionSubmitted = 3,
    CorrectionReviewed = 4,
    AnnouncementPublished = 5
}

public enum LateDeductionMode
{
    None = 1,
    PerMinuteProportional = 2,
    FixedPerMinute = 3,
    GraceExcludedProportional = 4
}

public enum PayrollRunStatus
{
    Draft = 1,
    Locked = 2
}

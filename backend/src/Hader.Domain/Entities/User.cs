using Hader.Domain.Enums;

namespace Hader.Domain.Entities;

public sealed class User
{
    public Guid Id { get; set; }
    public Guid? CompanyId { get; set; }
    public Company? Company { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public AdminTier? AdminTier { get; set; }
    public string? JobTitle { get; set; }
    public bool IsActive { get; set; } = true;
    public bool MustChangePassword { get; set; } = true;
    public int AccessFailedCount { get; set; }
    public DateTime? LockoutEndUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<Device> Devices { get; set; } = new List<Device>();
    public ICollection<WebSession> WebSessions { get; set; } = new List<WebSession>();
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
    public ICollection<RecoveryCode> RecoveryCodes { get; set; } = new List<RecoveryCode>();
    public ICollection<Attendance> Attendances { get; set; } = new List<Attendance>();
}

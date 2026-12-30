using Hader.Domain.Enums;

namespace Hader.Domain.Entities;

public sealed class Company
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? LegalName { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? Industry { get; set; }
    public CompanyStatus Status { get; set; } = CompanyStatus.Active;
    public string? SubscriptionPlanCode { get; set; }
    public string? SuspensionReason { get; set; }
    public DateTime? ActivatedAtUtc { get; set; }
    public DateTime? SuspendedAtUtc { get; set; }
    public Guid? CreatedByPlatformAdminId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public int Version { get; set; } = 1;

    public ICollection<User> Users { get; set; } = new List<User>();
    public CompanySettings? Settings { get; set; }
    public PayrollRule? PayrollRule { get; set; }
    public ICollection<Holiday> Holidays { get; set; } = new List<Holiday>();
}

using Hader.Domain.Enums;

namespace Hader.Domain.Entities;

public sealed class CompanyRegistrationRequest
{
    public Guid Id { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string? LegalName { get; set; }
    public string CompanyEmail { get; set; } = string.Empty;
    public string? CompanyPhone { get; set; }
    public string? Address { get; set; }
    public string? Industry { get; set; }
    public string? Notes { get; set; }

    public string PrimaryAdminName { get; set; } = string.Empty;
    public string PrimaryAdminEmail { get; set; } = string.Empty;
    public string? PrimaryAdminPhone { get; set; }

    public string SecondaryAdminName { get; set; } = string.Empty;
    public string SecondaryAdminEmail { get; set; } = string.Empty;
    public string? SecondaryAdminPhone { get; set; }

    public RegistrationRequestStatus Status { get; set; } = RegistrationRequestStatus.Pending;
    public Guid? ReviewedById { get; set; }
    public User? ReviewedBy { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public string? RejectionReason { get; set; }
    public Guid? ApprovedCompanyId { get; set; }
    public Company? ApprovedCompany { get; set; }

    public DateTime CreatedAtUtc { get; set; }
    public int Version { get; set; } = 1;
}

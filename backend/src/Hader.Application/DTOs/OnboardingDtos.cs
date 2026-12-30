using Hader.Domain.Enums;

namespace Hader.Application.DTOs;

public sealed record PublicCompanyRegistrationRequest(
    string CompanyName,
    string? LegalName,
    string CompanyEmail,
    string? CompanyPhone,
    string? Address,
    string? Industry,
    string? Notes,
    string PrimaryAdminName,
    string PrimaryAdminEmail,
    string? PrimaryAdminPhone,
    string SecondaryAdminName,
    string SecondaryAdminEmail,
    string? SecondaryAdminPhone);

public sealed record PublicCompanyRegistrationReceiptDto(
    Guid Id,
    string CompanyName,
    RegistrationRequestStatus Status,
    DateTime CreatedAtUtc);

public sealed record CompanyAdminProvisionInput(
    string FullName,
    string Email,
    string? Phone,
    string? TemporaryPassword = null);

public sealed record ManualCreateCompanyRequest(
    string CompanyName,
    string? LegalName,
    string CompanyEmail,
    string? CompanyPhone,
    string? Address,
    string? Industry,
    CompanyAdminProvisionInput PrimaryAdmin,
    CompanyAdminProvisionInput SecondaryAdmin,
    string TimeZoneId = "Africa/Cairo");

public sealed record CompanyRegistrationRequestDto(
    Guid Id,
    string CompanyName,
    string? LegalName,
    string CompanyEmail,
    string? CompanyPhone,
    string? Address,
    string? Industry,
    string? Notes,
    string PrimaryAdminName,
    string PrimaryAdminEmail,
    string? PrimaryAdminPhone,
    string SecondaryAdminName,
    string SecondaryAdminEmail,
    string? SecondaryAdminPhone,
    RegistrationRequestStatus Status,
    Guid? ReviewedById,
    DateTime? ReviewedAtUtc,
    string? RejectionReason,
    Guid? ApprovedCompanyId,
    DateTime CreatedAtUtc);

public sealed record ApproveRegistrationRequest(
    string? PrimaryAdminTemporaryPassword = null,
    string? SecondaryAdminTemporaryPassword = null,
    string TimeZoneId = "Africa/Cairo");

public sealed record ProvisionedAdminCredentialDto(
    Guid UserId,
    string FullName,
    string Email,
    AdminTier AdminTier,
    string TemporaryPassword,
    bool EmailDelivered);

public sealed record CompanySummaryDto(
    Guid Id,
    string Name,
    string Slug,
    string? LegalName,
    string Email,
    string? Phone,
    string? Address,
    string? Industry,
    CompanyStatus Status,
    DateTime? ActivatedAtUtc,
    DateTime CreatedAtUtc);

public sealed record CompanyProvisionResultDto(
    CompanySummaryDto Company,
    ProvisionedAdminCredentialDto PrimaryAdmin,
    ProvisionedAdminCredentialDto SecondaryAdmin);

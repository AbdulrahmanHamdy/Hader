using Hader.Domain.Enums;

namespace Hader.Domain.Entities;

public sealed class Device
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public Company Company { get; set; } = null!;
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public string PublicKey { get; set; } = string.Empty;
    public string KeyAlgorithm { get; set; } = "ECDSA_P256_SHA256";
    public DevicePlatform Platform { get; set; }
    public string Model { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime RegisteredAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
}

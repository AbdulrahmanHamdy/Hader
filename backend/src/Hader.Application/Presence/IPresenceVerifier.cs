using Hader.Domain.Entities;

namespace Hader.Application.Presence;

public sealed record PresenceSignals(
    decimal Latitude,
    decimal Longitude,
    double AccuracyMeters,
    bool IsMockLocation,
    string? WifiBssid = null,
    string? BleBeaconId = null);

public sealed record PresenceVerificationResult(
    bool IsVerified,
    double DistanceMeters,
    string? FailureErrorCode = null,
    string? FailureMessage = null);

public interface IPresenceVerifier
{
    Task<PresenceVerificationResult> VerifyAsync(
        PresenceSignals signals,
        CompanySettings settings,
        CancellationToken cancellationToken = default);
}

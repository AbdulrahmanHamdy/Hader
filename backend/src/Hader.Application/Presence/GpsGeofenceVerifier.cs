using Hader.Domain.Common;
using Hader.Domain.Entities;

namespace Hader.Application.Presence;

/// <summary>
/// Server-authoritative Haversine distance calculation and GPS geofence verifier.
/// Future Wi-Fi BSSID or BLE beacon verifiers implement IPresenceVerifier alongside this class.
/// </summary>
public static class GeofenceCalculator
{
    private const double EarthRadiusMeters = 6_371_000.0;

    public static double CalculateHaversineMeters(
        decimal lat1,
        decimal lon1,
        decimal lat2,
        decimal lon2)
    {
        var dLat = DegreesToRadians((double)(lat2 - lat1));
        var dLon = DegreesToRadians((double)(lon2 - lon1));

        var rLat1 = DegreesToRadians((double)lat1);
        var rLat2 = DegreesToRadians((double)lat2);

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(rLat1) * Math.Cos(rLat2) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return Math.Round(EarthRadiusMeters * c, 2, MidpointRounding.AwayFromZero);
    }

    private static double DegreesToRadians(double degrees) => degrees * (Math.PI / 180.0);
}

public sealed class GpsGeofenceVerifier : IPresenceVerifier
{
    public Task<PresenceVerificationResult> VerifyAsync(
        PresenceSignals signals,
        CompanySettings settings,
        CancellationToken cancellationToken = default)
    {
        var distance = GeofenceCalculator.CalculateHaversineMeters(
            signals.Latitude,
            signals.Longitude,
            settings.OfficeLatitude,
            settings.OfficeLongitude);

        if (signals.IsMockLocation)
        {
            return Task.FromResult(new PresenceVerificationResult(
                false,
                distance,
                ErrorCodes.MockLocationDetected,
                "Mock or spoofed location is not permitted."));
        }

        if (signals.AccuracyMeters <= 0 || signals.AccuracyMeters > settings.MaxAccuracyMeters)
        {
            return Task.FromResult(new PresenceVerificationResult(
                false,
                distance,
                ErrorCodes.GpsAccuracyTooLow,
                $"GPS accuracy ({signals.AccuracyMeters:F1} m) exceeds the maximum allowed limit ({settings.MaxAccuracyMeters} m)."));
        }

        if (distance > settings.AllowedRadiusMeters)
        {
            return Task.FromResult(new PresenceVerificationResult(
                false,
                distance,
                ErrorCodes.OutsideGeofence,
                $"Distance from office ({distance:F1} m) exceeds the allowed radius ({settings.AllowedRadiusMeters} m)."));
        }

        return Task.FromResult(new PresenceVerificationResult(true, distance));
    }
}

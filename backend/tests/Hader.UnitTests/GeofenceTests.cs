using Hader.Application.Presence;
using Hader.Domain.Common;
using Hader.Domain.Entities;

namespace Hader.UnitTests;

public sealed class GeofenceTests
{
    private static CompanySettings CairoOffice() => new()
    {
        Id = 1,
        OfficeLatitude = 30.044420m,
        OfficeLongitude = 31.235712m,
        AllowedRadiusMeters = 100,
        MaxAccuracyMeters = 50
    };

    [Fact]
    public void Haversine_SameCoordinates_ReturnsZero()
    {
        var dist = GeofenceCalculator.CalculateHaversineMeters(30.044420m, 31.235712m, 30.044420m, 31.235712m);
        Assert.Equal(0, dist);
    }

    [Fact]
    public void Haversine_KnownOffset_ReturnsExpectedRange()
    {
        // ~0.0005 deg latitude is roughly 55.6 meters
        var dist = GeofenceCalculator.CalculateHaversineMeters(30.044420m, 31.235712m, 30.044920m, 31.235712m);
        Assert.InRange(dist, 50, 62);
    }

    [Fact]
    public async Task GpsVerifier_InsideGeofence_Passes()
    {
        var verifier = new GpsGeofenceVerifier();
        var result = await verifier.VerifyAsync(
            new PresenceSignals(30.044720m, 31.235712m, 15.0, false),
            CairoOffice());

        Assert.True(result.IsVerified);
        Assert.InRange(result.DistanceMeters, 25, 40);
        Assert.Null(result.FailureErrorCode);
    }

    [Fact]
    public async Task GpsVerifier_MockLocation_FailsEvenInsideOffice()
    {
        var verifier = new GpsGeofenceVerifier();
        var result = await verifier.VerifyAsync(
            new PresenceSignals(30.044420m, 31.235712m, 5.0, true),
            CairoOffice());

        Assert.False(result.IsVerified);
        Assert.Equal(ErrorCodes.MockLocationDetected, result.FailureErrorCode);
    }

    [Fact]
    public async Task GpsVerifier_PoorAccuracy_Fails()
    {
        var verifier = new GpsGeofenceVerifier();
        var result = await verifier.VerifyAsync(
            new PresenceSignals(30.044420m, 31.235712m, 75.0, false),
            CairoOffice());

        Assert.False(result.IsVerified);
        Assert.Equal(ErrorCodes.GpsAccuracyTooLow, result.FailureErrorCode);
    }

    [Fact]
    public async Task GpsVerifier_OutsideRadius_Fails()
    {
        var verifier = new GpsGeofenceVerifier();
        // ~0.002 deg lat ~ 222m
        var result = await verifier.VerifyAsync(
            new PresenceSignals(30.046420m, 31.235712m, 10.0, false),
            CairoOffice());

        Assert.False(result.IsVerified);
        Assert.Equal(ErrorCodes.OutsideGeofence, result.FailureErrorCode);
    }
}

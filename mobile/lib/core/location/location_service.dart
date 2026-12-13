import 'dart:math' as math;
import 'package:geolocator/geolocator.dart';

enum LocationReadError {
  serviceDisabled,
  permissionDenied,
  permissionDeniedForever,
  failed,
}

class LocationSnapshot {
  final double latitude;
  final double longitude;
  final double accuracyMeters;
  final bool isMocked;

  const LocationSnapshot({
    required this.latitude,
    required this.longitude,
    required this.accuracyMeters,
    required this.isMocked,
  });
}

class LocationReadResult {
  final LocationSnapshot? snapshot;
  final LocationReadError? error;

  const LocationReadResult._({this.snapshot, this.error});

  factory LocationReadResult.ok(LocationSnapshot snapshot) =>
      LocationReadResult._(snapshot: snapshot);

  factory LocationReadResult.failure(LocationReadError error) =>
      LocationReadResult._(error: error);

  bool get isSuccess => snapshot != null;
}

class LocationService {
  /// Foreground one-shot location read. Never uses background tracking.
  Future<LocationReadResult> readCurrentLocation() async {
    final serviceEnabled = await Geolocator.isLocationServiceEnabled();
    if (!serviceEnabled) {
      return LocationReadResult.failure(LocationReadError.serviceDisabled);
    }

    var permission = await Geolocator.checkPermission();
    if (permission == LocationPermission.denied) {
      permission = await Geolocator.requestPermission();
    }

    if (permission == LocationPermission.denied) {
      return LocationReadResult.failure(LocationReadError.permissionDenied);
    }

    if (permission == LocationPermission.deniedForever) {
      return LocationReadResult.failure(
        LocationReadError.permissionDeniedForever,
      );
    }

    try {
      final pos = await Geolocator.getCurrentPosition(
        locationSettings: const LocationSettings(
          accuracy: LocationAccuracy.high,
          timeLimit: Duration(seconds: 15),
        ),
      );
      return LocationReadResult.ok(
        LocationSnapshot(
          latitude: pos.latitude,
          longitude: pos.longitude,
          accuracyMeters: pos.accuracy,
          isMocked: pos.isMocked,
        ),
      );
    } catch (_) {
      return LocationReadResult.failure(LocationReadError.failed);
    }
  }

  Future<bool> openAppSettings() => Geolocator.openAppSettings();
  Future<bool> openLocationSettings() => Geolocator.openLocationSettings();

  /// Client-side preview only. The server performs the authoritative calculation.
  static double previewHaversineMeters(
    double lat1,
    double lon1,
    double lat2,
    double lon2,
  ) {
    const earthRadiusMeters = 6371000.0;
    final dLat = _degToRad(lat2 - lat1);
    final dLon = _degToRad(lon2 - lon1);
    final a = math.sin(dLat / 2) * math.sin(dLat / 2) +
        math.cos(_degToRad(lat1)) *
            math.cos(_degToRad(lat2)) *
            math.sin(dLon / 2) *
            math.sin(dLon / 2);
    final c = 2 * math.atan2(math.sqrt(a), math.sqrt(1 - a));
    return earthRadiusMeters * c;
  }

  static double _degToRad(double deg) => deg * (math.pi / 180.0);
}

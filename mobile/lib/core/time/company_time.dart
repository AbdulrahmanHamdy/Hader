import 'package:intl/intl.dart';
import 'package:timezone/data/latest_all.dart' as tz_data;
import 'package:timezone/timezone.dart' as tz;

/// Central time-zone utility for parsing UTC API timestamps and converting/formatting
/// them in the company's configured time zone (default `Africa/Cairo`), including DST.
abstract final class CompanyTime {
  static const String defaultTimeZoneId = 'Africa/Cairo';
  static bool _tzInitialized = false;

  static void ensureInitialized() {
    if (_tzInitialized) return;
    tz_data.initializeTimeZones();
    _tzInitialized = true;
  }

  /// Resolves an IANA time-zone ID, falling back to `Africa/Cairo` if blank/invalid.
  static tz.Location resolveLocation([String? timeZoneId]) {
    ensureInitialized();
    final id = (timeZoneId == null || timeZoneId.trim().isEmpty)
        ? defaultTimeZoneId
        : timeZoneId.trim();
    try {
      return tz.getLocation(id);
    } catch (_) {
      try {
        return tz.getLocation(defaultTimeZoneId);
      } catch (_) {
        return tz.UTC;
      }
    }
  }

  /// Parses an API ISO-8601 timestamp strictly as UTC (`isUtc == true`), even if
  /// an upstream payload omits a trailing `Z` or offset.
  static DateTime parseUtc(String raw) {
    final trimmed = raw.trim();
    final hasOffset = trimmed.endsWith('Z') ||
        trimmed.endsWith('z') ||
        RegExp(r'[+-]\d{2}:?\d{2}$').hasMatch(trimmed);
    return DateTime.parse(hasOffset ? trimmed : '${trimmed}Z').toUtc();
  }

  static DateTime? tryParseUtc(Object? raw) {
    if (raw == null) return null;
    final text = raw.toString().trim();
    if (text.isEmpty) return null;
    return parseUtc(text);
  }

  /// Converts a UTC [DateTime] into a wall-clock [DateTime] in [timeZoneId]
  /// (`Africa/Cairo` by default) so `DateFormat` always renders the intended company time.
  static DateTime toWallClock(DateTime utcOrInstant, {String? timeZoneId}) {
    final utc = utcOrInstant.isUtc ? utcOrInstant : utcOrInstant.toUtc();
    final location = resolveLocation(timeZoneId);
    final zoned = tz.TZDateTime.from(utc, location);
    return DateTime(
      zoned.year,
      zoned.month,
      zoned.day,
      zoned.hour,
      zoned.minute,
      zoned.second,
      zoned.millisecond,
      zoned.microsecond,
    );
  }

  /// Converts a wall-clock date/time in [timeZoneId] into a UTC [DateTime].
  static DateTime wallClockToUtc({
    required int year,
    required int month,
    required int day,
    int hour = 0,
    int minute = 0,
    int second = 0,
    String? timeZoneId,
  }) {
    final location = resolveLocation(timeZoneId);
    final zoned = tz.TZDateTime(
      location,
      year,
      month,
      day,
      hour,
      minute,
      second,
    );
    return zoned.toUtc();
  }

  /// Returns current wall-clock [DateTime] in the company time zone.
  static DateTime nowWallClock({String? timeZoneId}) {
    return toWallClock(DateTime.now().toUtc(), timeZoneId: timeZoneId);
  }

  static String formatTime(DateTime utcOrInstant, {String? timeZoneId}) {
    return DateFormat.Hm().format(
      toWallClock(utcOrInstant, timeZoneId: timeZoneId),
    );
  }

  static String formatDateTime(DateTime utcOrInstant, {String? timeZoneId}) {
    return DateFormat.yMd().add_Hm().format(
      toWallClock(utcOrInstant, timeZoneId: timeZoneId),
    );
  }

  static String formatDate(DateTime utcOrInstant, {String? timeZoneId}) {
    return DateFormat('yyyy-MM-dd').format(
      toWallClock(utcOrInstant, timeZoneId: timeZoneId),
    );
  }
}

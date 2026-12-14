import 'dart:io';
import 'package:flutter/foundation.dart';
import 'package:flutter_local_notifications/flutter_local_notifications.dart';
import 'package:hader_mobile/features/notifications/data/notification_models.dart';
import 'package:timezone/data/latest_all.dart' as tz_data;
import 'package:timezone/timezone.dart' as tz;

class LocalReminderService {
  static const _channelId = 'hader_reminders';
  static const _channelName = 'Attendance Reminders';
  static const _channelDesc = 'Daily check-in and check-out reminders';

  final FlutterLocalNotificationsPlugin _plugin;
  bool _initialized = false;
  bool _tzInitialized = false;

  LocalReminderService([FlutterLocalNotificationsPlugin? plugin])
      : _plugin = plugin ?? FlutterLocalNotificationsPlugin();

  Future<void> initialize() async {
    if (_initialized || kIsWeb) return;
    try {
      _ensureTz();
      const androidSettings = AndroidInitializationSettings('@mipmap/ic_launcher');
      const iosSettings = DarwinInitializationSettings(
        requestAlertPermission: false,
        requestBadgePermission: false,
        requestSoundPermission: false,
      );
      await _plugin.initialize(
        const InitializationSettings(
          android: androidSettings,
          iOS: iosSettings,
        ),
      );
      _initialized = true;
    } catch (_) {
      // Safe fallback in environments without platform channels (e.g. unit tests).
    }
  }

  Future<void> requestPermissions() async {
    if (kIsWeb) return;
    await initialize();
    if (!_initialized) return;
    try {
      if (Platform.isAndroid) {
        final androidImpl = _plugin.resolvePlatformSpecificImplementation<
            AndroidFlutterLocalNotificationsPlugin>();
        await androidImpl?.requestNotificationsPermission();
      } else if (Platform.isIOS) {
        final iosImpl = _plugin.resolvePlatformSpecificImplementation<
            IOSFlutterLocalNotificationsPlugin>();
        await iosImpl?.requestPermissions(alert: true, badge: true, sound: true);
      }
    } catch (_) {}
  }

  Future<int> syncReminders({
    required ReminderSchedule schedule,
    required bool enabled,
    required String checkInTitle,
    required String checkInBody,
    required String checkOutTitle,
    required String checkOutBody,
  }) async {
    if (kIsWeb) return 0;
    await initialize();
    if (!_initialized) return 0;

    await cancelAll();
    if (!enabled) return 0;

    final location = _resolveLocation(schedule.timeZoneId);
    final nowTz = tz.TZDateTime.now(location);
    final nowWallClock = DateTime(
      nowTz.year,
      nowTz.month,
      nowTz.day,
      nowTz.hour,
      nowTz.minute,
      nowTz.second,
    );

    final slots = schedule.computeReminderSlots(
      nowInCompanyTz: nowWallClock,
      daysAhead: 14,
    );

    const androidDetails = AndroidNotificationDetails(
      _channelId,
      _channelName,
      channelDescription: _channelDesc,
      importance: Importance.high,
      priority: Priority.high,
    );
    const iosDetails = DarwinNotificationDetails();
    const details = NotificationDetails(android: androidDetails, iOS: iosDetails);

    var scheduledCount = 0;
    for (final slot in slots) {
      final fireAt = tz.TZDateTime(
        location,
        slot.scheduledLocalDateTime.year,
        slot.scheduledLocalDateTime.month,
        slot.scheduledLocalDateTime.day,
        slot.scheduledLocalDateTime.hour,
        slot.scheduledLocalDateTime.minute,
      );

      await _plugin.zonedSchedule(
        slot.id,
        slot.isCheckIn ? checkInTitle : checkOutTitle,
        slot.isCheckIn ? checkInBody : checkOutBody,
        fireAt,
        details,
        androidScheduleMode: AndroidScheduleMode.inexactAllowWhileIdle,
        uiLocalNotificationDateInterpretation:
            UILocalNotificationDateInterpretation.absoluteTime,
      );
      scheduledCount++;
    }

    return scheduledCount;
  }

  Future<void> cancelAll() async {
    if (kIsWeb) return;
    await initialize();
    if (!_initialized) return;
    try {
      await _plugin.cancelAll();
    } catch (_) {}
  }

  void _ensureTz() {
    if (_tzInitialized) return;
    tz_data.initializeTimeZones();
    _tzInitialized = true;
  }

  tz.Location _resolveLocation(String timeZoneId) {
    _ensureTz();
    try {
      return tz.getLocation(timeZoneId);
    } catch (_) {
      return tz.UTC;
    }
  }
}

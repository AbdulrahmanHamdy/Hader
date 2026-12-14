import 'package:firebase_core/firebase_core.dart';
import 'package:firebase_messaging/firebase_messaging.dart';
import 'package:flutter/foundation.dart';

class FirebasePushService {
  bool _initialized = false;

  Future<bool> initializeSafely() async {
    if (kIsWeb) return false;
    if (_initialized) return true;
    try {
      if (Firebase.apps.isEmpty) {
        await Firebase.initializeApp();
      }
      _initialized = true;
      return true;
    } catch (_) {
      // Missing google-services.json or running inside widget tests: degrade gracefully.
      return false;
    }
  }

  Future<String?> getFcmToken({bool requestPermission = false}) async {
    final ready = await initializeSafely();
    if (!ready) return null;
    try {
      final messaging = FirebaseMessaging.instance;
      if (requestPermission) {
        await messaging.requestPermission(
          alert: true,
          badge: true,
          sound: true,
        );
      }
      return await messaging.getToken();
    } catch (_) {
      return null;
    }
  }

  Stream<String> get onTokenRefresh {
    if (!_initialized && Firebase.apps.isEmpty) {
      return const Stream.empty();
    }
    try {
      return FirebaseMessaging.instance.onTokenRefresh;
    } catch (_) {
      return const Stream.empty();
    }
  }

  Stream<RemoteMessage> get onMessage {
    if (!_initialized && Firebase.apps.isEmpty) {
      return const Stream.empty();
    }
    try {
      return FirebaseMessaging.onMessage;
    } catch (_) {
      return const Stream.empty();
    }
  }
}

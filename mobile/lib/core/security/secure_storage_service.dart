import 'dart:convert';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';

class StoredSession {
  final String accessToken;
  final String refreshToken;
  final String userJson;

  const StoredSession({
    required this.accessToken,
    required this.refreshToken,
    required this.userJson,
  });
}

class SecureStorageService {
  static const _kAccessToken = 'hader_access_token';
  static const _kRefreshToken = 'hader_refresh_token';
  static const _kUserJson = 'hader_user_json';
  static const _kBoundEmail = 'hader_bound_email';
  static const _kLocale = 'hader_locale';
  static const _kThemeMode = 'hader_theme_mode';
  static const _kRemindersEnabled = 'hader_reminders_enabled';

  final FlutterSecureStorage _storage;

  SecureStorageService([FlutterSecureStorage? storage])
      : _storage = storage ??
            const FlutterSecureStorage(
              aOptions: AndroidOptions(encryptedSharedPreferences: true),
              iOptions: IOSOptions(
                accessibility: KeychainAccessibility.first_unlock_this_device,
              ),
            );

  Future<void> saveSession({
    required String accessToken,
    required String refreshToken,
    required Map<String, dynamic> userJson,
  }) async {
    await Future.wait([
      _storage.write(key: _kAccessToken, value: accessToken),
      _storage.write(key: _kRefreshToken, value: refreshToken),
      _storage.write(key: _kUserJson, value: jsonEncode(userJson)),
    ]);
  }

  Future<StoredSession?> readSession() async {
    final access = await _storage.read(key: _kAccessToken);
    final refresh = await _storage.read(key: _kRefreshToken);
    final user = await _storage.read(key: _kUserJson);
    if (access == null || refresh == null || user == null) {
      return null;
    }
    return StoredSession(
      accessToken: access,
      refreshToken: refresh,
      userJson: user,
    );
  }

  Future<String?> readAccessToken() => _storage.read(key: _kAccessToken);
  Future<String?> readRefreshToken() => _storage.read(key: _kRefreshToken);

  Future<void> clearSession() async {
    await Future.wait([
      _storage.delete(key: _kAccessToken),
      _storage.delete(key: _kRefreshToken),
      _storage.delete(key: _kUserJson),
    ]);
  }

  Future<void> saveBoundEmail(String email) =>
      _storage.write(key: _kBoundEmail, value: email.trim().toLowerCase());

  Future<String?> readBoundEmail() => _storage.read(key: _kBoundEmail);

  Future<void> clearBoundEmail() => _storage.delete(key: _kBoundEmail);

  Future<void> saveLocale(String code) => _storage.write(key: _kLocale, value: code);
  Future<String?> readLocale() => _storage.read(key: _kLocale);

  Future<void> saveThemeMode(String mode) => _storage.write(key: _kThemeMode, value: mode);
  Future<String?> readThemeMode() => _storage.read(key: _kThemeMode);

  Future<void> saveRemindersEnabled(bool enabled) =>
      _storage.write(key: _kRemindersEnabled, value: enabled ? 'true' : 'false');

  Future<bool> readRemindersEnabled() async {
    final v = await _storage.read(key: _kRemindersEnabled);
    return v != 'false';
  }
}

import 'dart:io';
import 'package:device_info_plus/device_info_plus.dart';
import 'package:dio/dio.dart';
import 'package:hader_mobile/core/network/api_exception.dart';
import 'package:hader_mobile/features/auth/data/auth_models.dart';

class AuthRepository {
  final Dio _dio;

  AuthRepository(this._dio);

  Future<LoginResult> login({
    required String email,
    required String password,
  }) async {
    try {
      final resp = await _dio.post<Map<String, dynamic>>(
        '/api/v1/auth/login',
        data: {'email': email.trim(), 'password': password},
        options: Options(extra: {'skipAuth': true}),
      );
      return LoginResult.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<LoginResult> recoveryLogin({
    required String email,
    required String password,
    required String recoveryCode,
  }) async {
    try {
      final resp = await _dio.post<Map<String, dynamic>>(
        '/api/v1/auth/recovery-login',
        data: {
          'email': email.trim(),
          'password': password,
          'recoveryCode': recoveryCode.trim(),
        },
        options: Options(extra: {'skipAuth': true}),
      );
      return LoginResult.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<({String nextStep, String? onboardingToken})> changePassword({
    String? currentPassword,
    required String newPassword,
    String? onboardingToken,
  }) async {
    try {
      final resp = await _dio.post<Map<String, dynamic>>(
        '/api/v1/auth/change-password',
        data: {
          if (currentPassword != null) 'currentPassword': currentPassword,
          'newPassword': newPassword,
        },
        options: onboardingToken != null
            ? Options(
                headers: {'Authorization': 'Bearer $onboardingToken'},
                extra: {'skipAuth': true},
              )
            : null,
      );
      final data = resp.data!;
      return (
        nextStep: data['nextStep'] as String,
        onboardingToken: data['onboardingToken'] as String?,
      );
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<RegisterDeviceResult> registerDevice({
    required String onboardingToken,
    required String publicKey,
  }) async {
    final info = await _readDeviceInfo();
    try {
      final resp = await _dio.post<Map<String, dynamic>>(
        '/api/v1/auth/register-device',
        data: {
          'publicKey': publicKey,
          'platform': info.platform,
          'model': info.model,
        },
        options: Options(
          headers: {'Authorization': 'Bearer $onboardingToken'},
          extra: {'skipAuth': true},
        ),
      );
      return RegisterDeviceResult.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<ChallengeResult> requestLoginChallenge(String email) async {
    try {
      final resp = await _dio.post<Map<String, dynamic>>(
        '/api/v1/auth/challenge',
        data: {'email': email.trim(), 'purpose': 'Login'},
        options: Options(extra: {'skipAuth': true}),
      );
      return ChallengeResult.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<AuthTokensResult> verifyChallenge({
    required String challengeId,
    required String signature,
    String? onboardingToken,
  }) async {
    try {
      final resp = await _dio.post<Map<String, dynamic>>(
        '/api/v1/auth/verify',
        data: {
          'challengeId': challengeId,
          'signature': signature,
        },
        options: Options(
          headers: onboardingToken != null
              ? {'Authorization': 'Bearer $onboardingToken'}
              : null,
          extra: {'skipAuth': true},
        ),
      );
      return AuthTokensResult.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<void> logout(String? refreshToken) async {
    try {
      await _dio.post<void>(
        '/api/v1/auth/logout',
        data: {'refreshToken': refreshToken},
      );
    } catch (_) {
      // Clear local session regardless of server connectivity
    }
  }

  Future<({String platform, String model})> _readDeviceInfo() async {
    final plugin = DeviceInfoPlugin();
    if (Platform.isAndroid) {
      final android = await plugin.androidInfo;
      return (platform: 'Android', model: '${android.manufacturer} ${android.model}'.trim());
    }
    if (Platform.isIOS) {
      final ios = await plugin.iosInfo;
      return (platform: 'iOS', model: ios.utsname.machine);
    }
    return (platform: 'Android', model: 'Mobile Device');
  }
}

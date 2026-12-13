import 'package:dio/dio.dart';
import 'package:hader_mobile/core/config/app_config.dart';
import 'package:hader_mobile/core/security/secure_storage_service.dart';

typedef SessionExpiredCallback = Future<void> Function();

class DioClient {
  final Dio dio;
  final SecureStorageService _storage;
  final SessionExpiredCallback _onSessionExpired;
  Future<String?>? _refreshInFlight;

  DioClient({
    required SecureStorageService storage,
    required SessionExpiredCallback onSessionExpired,
    String? baseUrl,
  })  : _storage = storage,
        _onSessionExpired = onSessionExpired,
        dio = Dio(
          BaseOptions(
            baseUrl: baseUrl ?? AppConfig.apiBaseUrl,
            connectTimeout: AppConfig.connectTimeout,
            receiveTimeout: AppConfig.receiveTimeout,
            headers: {
              'Content-Type': 'application/json',
              'Accept': 'application/json',
            },
          ),
        ) {
    dio.interceptors.add(
      QueuedInterceptorsWrapper(
        onRequest: (options, handler) async {
          if (options.extra['skipAuth'] != true &&
              !options.headers.containsKey('Authorization')) {
            final token = await _storage.readAccessToken();
            if (token != null && token.isNotEmpty) {
              options.headers['Authorization'] = 'Bearer $token';
            }
          }
          handler.next(options);
        },
        onError: (error, handler) async {
          final request = error.requestOptions;
          final isAuthEndpoint = request.path.startsWith('/api/v1/auth/');
          if (error.response?.statusCode == 401 &&
              !isAuthEndpoint &&
              request.extra['retried'] != true) {
            final newToken = await _refreshAccessTokenSingleFlight();
            if (newToken != null) {
              request.extra['retried'] = true;
              request.headers['Authorization'] = 'Bearer $newToken';
              try {
                final retryResponse = await dio.fetch<dynamic>(request);
                return handler.resolve(retryResponse);
              } on DioException catch (retryErr) {
                return handler.next(retryErr);
              }
            }
          }
          handler.next(error);
        },
      ),
    );
  }

  Future<String?> _refreshAccessTokenSingleFlight() {
    _refreshInFlight ??= _performRefresh().whenComplete(() {
      _refreshInFlight = null;
    });
    return _refreshInFlight!;
  }

  Future<String?> _performRefresh() async {
    final refreshToken = await _storage.readRefreshToken();
    if (refreshToken == null || refreshToken.isEmpty) {
      await _onSessionExpired();
      return null;
    }

    try {
      final refreshDio = Dio(
        BaseOptions(
          baseUrl: dio.options.baseUrl,
          connectTimeout: AppConfig.connectTimeout,
          receiveTimeout: AppConfig.receiveTimeout,
        ),
      );
      final resp = await refreshDio.post<Map<String, dynamic>>(
        '/api/v1/auth/refresh',
        data: {'refreshToken': refreshToken},
      );
      final data = resp.data;
      if (data == null) {
        await _onSessionExpired();
        return null;
      }

      final accessToken = data['accessToken'] as String;
      final nextRefresh = data['refreshToken'] as String;
      final userJson = data['user'] as Map<String, dynamic>;

      await _storage.saveSession(
        accessToken: accessToken,
        refreshToken: nextRefresh,
        userJson: userJson,
      );
      return accessToken;
    } catch (_) {
      await _onSessionExpired();
      return null;
    }
  }
}

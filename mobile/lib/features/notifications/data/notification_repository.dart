import 'package:dio/dio.dart';
import 'package:hader_mobile/core/network/api_exception.dart';
import 'package:hader_mobile/features/notifications/data/notification_models.dart';

class NotificationRepository {
  final Dio _dio;

  NotificationRepository(this._dio);

  Future<NotificationsPage> getNotifications({
    bool? unreadOnly,
    int page = 1,
    int pageSize = 20,
  }) async {
    try {
      final resp = await _dio.get<Map<String, dynamic>>(
        '/api/v1/notifications',
        queryParameters: {
          if (unreadOnly != null) 'unreadOnly': unreadOnly,
          'page': page,
          'pageSize': pageSize,
        },
      );
      return NotificationsPage.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<NotificationItem> markRead(String id) async {
    try {
      final resp = await _dio.post<Map<String, dynamic>>(
        '/api/v1/notifications/$id/read',
      );
      return NotificationItem.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<int> markAllRead() async {
    try {
      final resp = await _dio.post<Map<String, dynamic>>(
        '/api/v1/notifications/read-all',
      );
      return (resp.data?['updatedCount'] as num?)?.toInt() ?? 0;
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<void> registerPushToken({
    required String token,
    required String platform,
  }) async {
    try {
      await _dio.put<void>(
        '/api/v1/notifications/push-token',
        data: {
          'token': token,
          'platform': platform,
        },
      );
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<ReminderSchedule> getReminderSchedule() async {
    try {
      final resp = await _dio.get<Map<String, dynamic>>(
        '/api/v1/notifications/reminder-schedule',
      );
      return ReminderSchedule.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }
}

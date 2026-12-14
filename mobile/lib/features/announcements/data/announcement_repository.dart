import 'dart:typed_data';
import 'package:dio/dio.dart';
import 'package:hader_mobile/core/network/api_exception.dart';
import 'package:hader_mobile/features/announcements/data/announcement_models.dart';

class AnnouncementRepository {
  final Dio _dio;

  AnnouncementRepository(this._dio);

  Future<AnnouncementsPage> getAnnouncements({
    int page = 1,
    int pageSize = 20,
  }) async {
    try {
      final resp = await _dio.get<Map<String, dynamic>>(
        '/api/v1/announcements',
        queryParameters: {'page': page, 'pageSize': pageSize},
      );
      return AnnouncementsPage.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<AnnouncementItem> markRead(String id) async {
    try {
      final resp = await _dio.post<Map<String, dynamic>>(
        '/api/v1/announcements/$id/read',
      );
      return AnnouncementItem.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<Uint8List> downloadImageBytes(String id) async {
    try {
      final resp = await _dio.get<List<int>>(
        '/api/v1/announcements/$id/image',
        options: Options(responseType: ResponseType.bytes),
      );
      return Uint8List.fromList(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<AnnouncementsPage> getAdminAnnouncements({
    bool includeExpired = true,
    int page = 1,
    int pageSize = 50,
  }) async {
    try {
      final resp = await _dio.get<Map<String, dynamic>>(
        '/api/v1/admin/announcements',
        queryParameters: {
          'includeExpired': includeExpired,
          'page': page,
          'pageSize': pageSize,
        },
      );
      return AnnouncementsPage.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<AnnouncementItem> createAnnouncement({
    required String title,
    required String body,
    required bool isPinned,
    DateTime? expiresAtUtc,
    String? imagePath,
    String? imageFileName,
  }) async {
    try {
      final form = FormData.fromMap({
        'Title': title.trim(),
        'Body': body.trim(),
        'IsPinned': isPinned,
        if (expiresAtUtc != null)
          'ExpiresAtUtc': expiresAtUtc.toUtc().toIso8601String(),
        if (imagePath != null)
          'Image': await MultipartFile.fromFile(
            imagePath,
            filename: imageFileName,
          ),
      });

      final resp = await _dio.post<Map<String, dynamic>>(
        '/api/v1/admin/announcements',
        data: form,
      );
      return AnnouncementItem.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<AnnouncementItem> updateAnnouncement({
    required String id,
    required String title,
    required String body,
    required bool isPinned,
    DateTime? expiresAtUtc,
    bool removeImage = false,
    String? imagePath,
    String? imageFileName,
  }) async {
    try {
      final form = FormData.fromMap({
        'Title': title.trim(),
        'Body': body.trim(),
        'IsPinned': isPinned,
        'RemoveImage': removeImage,
        if (expiresAtUtc != null)
          'ExpiresAtUtc': expiresAtUtc.toUtc().toIso8601String(),
        if (imagePath != null)
          'Image': await MultipartFile.fromFile(
            imagePath,
            filename: imageFileName,
          ),
      });

      final resp = await _dio.put<Map<String, dynamic>>(
        '/api/v1/admin/announcements/$id',
        data: form,
      );
      return AnnouncementItem.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<void> deleteAnnouncement(String id) async {
    try {
      await _dio.delete<void>('/api/v1/admin/announcements/$id');
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }
}

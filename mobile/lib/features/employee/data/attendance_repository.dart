import 'package:dio/dio.dart';
import 'package:hader_mobile/core/network/api_exception.dart';
import 'package:hader_mobile/features/auth/data/auth_models.dart';
import 'package:hader_mobile/features/employee/data/attendance_models.dart';

class AttendanceRepository {
  final Dio _dio;

  AttendanceRepository(this._dio);

  Future<AttendanceStatus> getStatus() async {
    try {
      final resp = await _dio.get<Map<String, dynamic>>(
        '/api/v1/attendance/status',
      );
      return AttendanceStatus.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<ChallengeResult> requestAttendanceChallenge(String purpose) async {
    try {
      final resp = await _dio.post<Map<String, dynamic>>(
        '/api/v1/auth/challenge',
        data: {'purpose': purpose},
      );
      return ChallengeResult.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<AttendanceRecord> checkIn({
    required String challengeId,
    required String signature,
    required double latitude,
    required double longitude,
    required double accuracyMeters,
    required bool isMockLocation,
  }) async {
    try {
      final resp = await _dio.post<Map<String, dynamic>>(
        '/api/v1/attendance/check-in',
        data: {
          'challengeId': challengeId,
          'signature': signature,
          'latitude': latitude,
          'longitude': longitude,
          'accuracyMeters': accuracyMeters,
          'isMockLocation': isMockLocation,
        },
      );
      return AttendanceRecord.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<AttendanceRecord> checkOut({
    required String challengeId,
    required String signature,
    required double latitude,
    required double longitude,
    required double accuracyMeters,
    required bool isMockLocation,
  }) async {
    try {
      final resp = await _dio.post<Map<String, dynamic>>(
        '/api/v1/attendance/check-out',
        data: {
          'challengeId': challengeId,
          'signature': signature,
          'latitude': latitude,
          'longitude': longitude,
          'accuracyMeters': accuracyMeters,
          'isMockLocation': isMockLocation,
        },
      );
      return AttendanceRecord.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<PagedResult<AttendanceRecord>> getMyHistory({
    String? fromDate,
    String? toDate,
    int page = 1,
    int pageSize = 20,
  }) async {
    try {
      final resp = await _dio.get<Map<String, dynamic>>(
        '/api/v1/attendance/me',
        queryParameters: {
          if (fromDate != null) 'from': fromDate,
          if (toDate != null) 'to': toDate,
          'page': page,
          'pageSize': pageSize,
        },
      );
      final data = resp.data!;
      final rawItems = (data['items'] as List<dynamic>)
          .cast<Map<String, dynamic>>()
          .map(AttendanceRecord.fromJson)
          .toList();

      return PagedResult(
        items: rawItems,
        page: data['page'] as int,
        pageSize: data['pageSize'] as int,
        totalCount: data['totalCount'] as int,
        totalPages: data['totalPages'] as int,
      );
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<MonthlySummary> getMySummary({
    required int year,
    required int month,
  }) async {
    try {
      final resp = await _dio.get<Map<String, dynamic>>(
        '/api/v1/attendance/me/summary',
        queryParameters: {'year': year, 'month': month},
      );
      return MonthlySummary.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }
}

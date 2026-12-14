import 'package:dio/dio.dart';
import 'package:hader_mobile/core/network/api_exception.dart';
import 'package:hader_mobile/features/corrections/data/correction_models.dart';
import 'package:hader_mobile/features/employee/data/attendance_models.dart';
import 'package:hader_mobile/features/leave/data/leave_models.dart';

class CorrectionRepository {
  final Dio _dio;

  CorrectionRepository(this._dio);

  Future<PagedResult<CorrectionRequestItem>> getMyRequests({
    RequestStatus? status,
    int page = 1,
    int pageSize = 20,
  }) async {
    try {
      final resp = await _dio.get<Map<String, dynamic>>(
        '/api/v1/corrections/me',
        queryParameters: {
          if (status != null) 'status': status.apiValue,
          'page': page,
          'pageSize': pageSize,
        },
      );
      return _parsePaged(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<CorrectionRequestItem> createRequest({
    required String workDate,
    DateTime? proposedCheckInUtc,
    DateTime? proposedCheckOutUtc,
    required String reason,
  }) async {
    try {
      final resp = await _dio.post<Map<String, dynamic>>(
        '/api/v1/corrections',
        data: {
          'workDate': workDate,
          'proposedCheckInUtc': proposedCheckInUtc?.toUtc().toIso8601String(),
          'proposedCheckOutUtc': proposedCheckOutUtc?.toUtc().toIso8601String(),
          'reason': reason.trim(),
        },
      );
      return CorrectionRequestItem.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<CorrectionRequestItem> cancelRequest(String id) async {
    try {
      final resp = await _dio.post<Map<String, dynamic>>(
        '/api/v1/corrections/$id/cancel',
      );
      return CorrectionRequestItem.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<PagedResult<CorrectionRequestItem>> getAdminRequests({
    String? employeeId,
    RequestStatus? status,
    int page = 1,
    int pageSize = 20,
  }) async {
    try {
      final resp = await _dio.get<Map<String, dynamic>>(
        '/api/v1/admin/corrections',
        queryParameters: {
          if (employeeId != null) 'employeeId': employeeId,
          if (status != null) 'status': status.apiValue,
          'page': page,
          'pageSize': pageSize,
        },
      );
      return _parsePaged(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<CorrectionRequestItem> approveRequest(String id) async {
    try {
      final resp = await _dio.post<Map<String, dynamic>>(
        '/api/v1/admin/corrections/$id/approve',
      );
      return CorrectionRequestItem.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<CorrectionRequestItem> rejectRequest(String id, String reason) async {
    try {
      final resp = await _dio.post<Map<String, dynamic>>(
        '/api/v1/admin/corrections/$id/reject',
        data: {'reason': reason.trim()},
      );
      return CorrectionRequestItem.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  PagedResult<CorrectionRequestItem> _parsePaged(Map<String, dynamic> data) {
    final items = (data['items'] as List<dynamic>)
        .cast<Map<String, dynamic>>()
        .map(CorrectionRequestItem.fromJson)
        .toList();
    return PagedResult(
      items: items,
      page: data['page'] as int,
      pageSize: data['pageSize'] as int,
      totalCount: data['totalCount'] as int,
      totalPages: data['totalPages'] as int,
    );
  }
}

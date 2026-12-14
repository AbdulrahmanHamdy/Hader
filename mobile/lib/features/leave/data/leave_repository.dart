import 'dart:typed_data';
import 'package:dio/dio.dart';
import 'package:hader_mobile/core/network/api_exception.dart';
import 'package:hader_mobile/features/employee/data/attendance_models.dart';
import 'package:hader_mobile/features/leave/data/leave_models.dart';

class LeaveRepository {
  final Dio _dio;

  LeaveRepository(this._dio);

  Future<LeaveBalance> getMyBalance({int? year}) async {
    try {
      final resp = await _dio.get<Map<String, dynamic>>(
        '/api/v1/leave/balance',
        queryParameters: {if (year != null) 'year': year},
      );
      return LeaveBalance.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<PagedResult<LeaveRequestItem>> getMyRequests({
    RequestStatus? status,
    int page = 1,
    int pageSize = 20,
  }) async {
    try {
      final resp = await _dio.get<Map<String, dynamic>>(
        '/api/v1/leave/requests',
        queryParameters: {
          if (status != null) 'status': status.apiValue,
          'page': page,
          'pageSize': pageSize,
        },
      );
      return _parsePagedRequests(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<LeaveRequestItem> createRequest({
    required LeaveType type,
    required String startDate,
    required String endDate,
    int? permissionMinutes,
    required String reason,
    String? attachmentPath,
    String? attachmentFileName,
  }) async {
    try {
      final form = FormData.fromMap({
        'Type': type.apiValue,
        'StartDate': startDate,
        'EndDate': endDate,
        if (permissionMinutes != null) 'PermissionMinutes': permissionMinutes,
        'Reason': reason.trim(),
        if (attachmentPath != null)
          'Attachment': await MultipartFile.fromFile(
            attachmentPath,
            filename: attachmentFileName,
          ),
      });

      final resp = await _dio.post<Map<String, dynamic>>(
        '/api/v1/leave/requests',
        data: form,
      );
      return LeaveRequestItem.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<LeaveRequestItem> cancelMyRequest(String id) async {
    try {
      final resp = await _dio.post<Map<String, dynamic>>(
        '/api/v1/leave/requests/$id/cancel',
      );
      return LeaveRequestItem.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<Uint8List> downloadAttachmentBytes(String requestId) async {
    try {
      final resp = await _dio.get<List<int>>(
        '/api/v1/leave/requests/$requestId/attachment',
        options: Options(responseType: ResponseType.bytes),
      );
      return Uint8List.fromList(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<PagedResult<LeaveRequestItem>> getAdminRequests({
    String? employeeId,
    RequestStatus? status,
    LeaveType? type,
    int page = 1,
    int pageSize = 20,
  }) async {
    try {
      final resp = await _dio.get<Map<String, dynamic>>(
        '/api/v1/admin/leave/requests',
        queryParameters: {
          if (employeeId != null) 'employeeId': employeeId,
          if (status != null) 'status': status.apiValue,
          if (type != null) 'type': type.apiValue,
          'page': page,
          'pageSize': pageSize,
        },
      );
      return _parsePagedRequests(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<LeaveRequestItem> approveRequest(String id) async {
    try {
      final resp = await _dio.post<Map<String, dynamic>>(
        '/api/v1/admin/leave/requests/$id/approve',
      );
      return LeaveRequestItem.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<LeaveRequestItem> rejectRequest(String id, String reason) async {
    try {
      final resp = await _dio.post<Map<String, dynamic>>(
        '/api/v1/admin/leave/requests/$id/reject',
        data: {'reason': reason.trim()},
      );
      return LeaveRequestItem.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<LeaveRequestItem> cancelApprovedRequest(
    String id, {
    String? reason,
  }) async {
    try {
      final resp = await _dio.post<Map<String, dynamic>>(
        '/api/v1/admin/leave/requests/$id/cancel',
        data: {'reason': reason?.trim()},
      );
      return LeaveRequestItem.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<PagedResult<LeaveBalance>> getAdminBalances({
    int? year,
    int page = 1,
    int pageSize = 50,
  }) async {
    try {
      final resp = await _dio.get<Map<String, dynamic>>(
        '/api/v1/admin/leave/balances',
        queryParameters: {
          if (year != null) 'year': year,
          'page': page,
          'pageSize': pageSize,
        },
      );
      final data = resp.data!;
      final items = (data['items'] as List<dynamic>)
          .cast<Map<String, dynamic>>()
          .map(LeaveBalance.fromJson)
          .toList();
      return PagedResult(
        items: items,
        page: data['page'] as int,
        pageSize: data['pageSize'] as int,
        totalCount: data['totalCount'] as int,
        totalPages: data['totalPages'] as int,
      );
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<LeaveBalance> setBalance({
    required String userId,
    required int year,
    required double annualTotalDays,
    required double sickTotalDays,
  }) async {
    try {
      final resp = await _dio.put<Map<String, dynamic>>(
        '/api/v1/admin/leave/balances/$userId',
        queryParameters: {'year': year},
        data: {
          'annualTotalDays': annualTotalDays,
          'sickTotalDays': sickTotalDays,
        },
      );
      return LeaveBalance.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  PagedResult<LeaveRequestItem> _parsePagedRequests(Map<String, dynamic> data) {
    final items = (data['items'] as List<dynamic>)
        .cast<Map<String, dynamic>>()
        .map(LeaveRequestItem.fromJson)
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

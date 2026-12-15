import 'dart:typed_data';
import 'package:dio/dio.dart';
import 'package:hader_mobile/core/network/api_exception.dart';
import 'package:hader_mobile/features/admin/data/admin_models.dart';
import 'package:hader_mobile/features/auth/data/auth_models.dart';
import 'package:hader_mobile/features/employee/data/attendance_models.dart';

class AdminRepository {
  final Dio _dio;

  AdminRepository(this._dio);

  Future<DashboardStats> getDashboard() async {
    try {
      final resp =
          await _dio.get<Map<String, dynamic>>('/api/v1/admin/dashboard');
      return DashboardStats.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<PagedResult<EmployeeListItem>> getEmployees({
    String? search,
    bool? isActive,
    int page = 1,
    int pageSize = 20,
  }) async {
    try {
      final resp = await _dio.get<Map<String, dynamic>>(
        '/api/v1/admin/employees',
        queryParameters: {
          if (search != null && search.trim().isNotEmpty) 'search': search.trim(),
          if (isActive != null) 'isActive': isActive,
          'page': page,
          'pageSize': pageSize,
        },
      );
      final data = resp.data!;
      final items = (data['items'] as List<dynamic>)
          .cast<Map<String, dynamic>>()
          .map(EmployeeListItem.fromJson)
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

  Future<EmployeeDetail> getEmployee(String id) async {
    try {
      final resp = await _dio.get<Map<String, dynamic>>(
        '/api/v1/admin/employees/$id',
      );
      return EmployeeDetail.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<EmployeeDetail> createEmployee({
    required String fullName,
    required String email,
    String? phone,
    required UserRole role,
    String? jobTitle,
    required String temporaryPassword,
  }) async {
    try {
      final resp = await _dio.post<Map<String, dynamic>>(
        '/api/v1/admin/employees',
        data: {
          'fullName': fullName.trim(),
          'email': email.trim(),
          'phone': phone?.trim().isEmpty == true ? null : phone?.trim(),
          'role': role == UserRole.admin ? 'Admin' : 'Employee',
          'jobTitle':
              jobTitle?.trim().isEmpty == true ? null : jobTitle?.trim(),
          'temporaryPassword': temporaryPassword,
        },
      );
      return EmployeeDetail.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<EmployeeDetail> updateEmployee(
    String id, {
    required String fullName,
    required String email,
    String? phone,
    required UserRole role,
    String? jobTitle,
  }) async {
    try {
      final resp = await _dio.put<Map<String, dynamic>>(
        '/api/v1/admin/employees/$id',
        data: {
          'fullName': fullName.trim(),
          'email': email.trim(),
          'phone': phone?.trim().isEmpty == true ? null : phone?.trim(),
          'role': role == UserRole.admin ? 'Admin' : 'Employee',
          'jobTitle':
              jobTitle?.trim().isEmpty == true ? null : jobTitle?.trim(),
        },
      );
      return EmployeeDetail.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<EmployeeDetail> updateEmployeeStatus(String id, bool isActive) async {
    try {
      final resp = await _dio.patch<Map<String, dynamic>>(
        '/api/v1/admin/employees/$id/status',
        data: {'isActive': isActive},
      );
      return EmployeeDetail.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<void> resetEmployeePassword(String id, String temporaryPassword) async {
    try {
      await _dio.post<void>(
        '/api/v1/admin/employees/$id/reset-password',
        data: {'temporaryPassword': temporaryPassword},
      );
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<void> resetEmployeeDevice(String id) async {
    try {
      await _dio.post<void>('/api/v1/admin/employees/$id/reset-device');
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<List<String>> regenerateRecoveryCodes() async {
    try {
      final resp = await _dio.post<Map<String, dynamic>>(
        '/api/v1/admin/recovery-codes/regenerate',
      );
      return (resp.data!['codes'] as List<dynamic>).cast<String>();
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<CompanySettingsModel> getSettings() async {
    try {
      final resp =
          await _dio.get<Map<String, dynamic>>('/api/v1/admin/settings');
      return CompanySettingsModel.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<CompanySettingsModel> updateSettings({
    required String companyName,
    required double officeLatitude,
    required double officeLongitude,
    required int allowedRadiusMeters,
    required int maxAccuracyMeters,
    required String workStartTime,
    required String workEndTime,
    required int lateGraceMinutes,
    required List<int> weekendDays,
    required String timeZoneId,
    int correctionMaxDaysBack = 7,
  }) async {
    try {
      final resp = await _dio.put<Map<String, dynamic>>(
        '/api/v1/admin/settings',
        data: {
          'companyName': companyName.trim(),
          'officeLatitude': officeLatitude,
          'officeLongitude': officeLongitude,
          'allowedRadiusMeters': allowedRadiusMeters,
          'maxAccuracyMeters': maxAccuracyMeters,
          'workStartTime': workStartTime,
          'workEndTime': workEndTime,
          'lateGraceMinutes': lateGraceMinutes,
          'weekendDays': weekendDays,
          'timeZoneId': timeZoneId.trim(),
          'correctionMaxDaysBack': correctionMaxDaysBack,
        },
      );
      return CompanySettingsModel.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<List<HolidayItem>> getHolidays({int? year}) async {
    try {
      final resp = await _dio.get<List<dynamic>>(
        '/api/v1/admin/holidays',
        queryParameters: {if (year != null) 'year': year},
      );
      return resp.data!
          .cast<Map<String, dynamic>>()
          .map(HolidayItem.fromJson)
          .toList();
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<HolidayItem> createHoliday(String date, String name) async {
    try {
      final resp = await _dio.post<Map<String, dynamic>>(
        '/api/v1/admin/holidays',
        data: {'date': date, 'name': name.trim()},
      );
      return HolidayItem.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<void> deleteHoliday(String id) async {
    try {
      await _dio.delete<void>('/api/v1/admin/holidays/$id');
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<PagedResult<AttendanceAdminItem>> getAttendance({
    String? employeeId,
    String? from,
    String? to,
    bool missingCheckOutOnly = false,
    int page = 1,
    int pageSize = 20,
  }) async {
    try {
      final resp = await _dio.get<Map<String, dynamic>>(
        '/api/v1/admin/attendance',
        queryParameters: {
          if (employeeId != null) 'employeeId': employeeId,
          if (from != null) 'from': from,
          if (to != null) 'to': to,
          'missingCheckOutOnly': missingCheckOutOnly,
          'page': page,
          'pageSize': pageSize,
        },
      );
      final data = resp.data!;
      final items = (data['items'] as List<dynamic>)
          .cast<Map<String, dynamic>>()
          .map(AttendanceAdminItem.fromJson)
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

  Future<AttendanceDetail> getAttendanceDetail(String id) async {
    try {
      final resp = await _dio.get<Map<String, dynamic>>(
        '/api/v1/admin/attendance/$id',
      );
      return AttendanceDetail.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<AttendanceDetail> manualEditAttendance(
    String id, {
    DateTime? checkInUtc,
    DateTime? checkOutUtc,
    required String reason,
  }) async {
    try {
      final resp = await _dio.put<Map<String, dynamic>>(
        '/api/v1/admin/attendance/$id',
        data: {
          'checkInUtc': checkInUtc?.toUtc().toIso8601String(),
          'checkOutUtc': checkOutUtc?.toUtc().toIso8601String(),
          'reason': reason.trim(),
        },
      );
      return AttendanceDetail.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<AttendanceDetail> manualUpsertAttendance({
    required String userId,
    required String workDate,
    DateTime? checkInUtc,
    DateTime? checkOutUtc,
    required String reason,
  }) async {
    try {
      final resp = await _dio.post<Map<String, dynamic>>(
        '/api/v1/admin/attendance/manual',
        data: {
          'userId': userId,
          'workDate': workDate,
          'checkInUtc': checkInUtc?.toUtc().toIso8601String(),
          'checkOutUtc': checkOutUtc?.toUtc().toIso8601String(),
          'reason': reason.trim(),
        },
      );
      return AttendanceDetail.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<List<MonthlyReportRow>> getMonthlyReport({
    required int year,
    required int month,
    String? employeeId,
  }) async {
    try {
      final resp = await _dio.get<List<dynamic>>(
        '/api/v1/admin/reports/monthly',
        queryParameters: {
          'year': year,
          'month': month,
          if (employeeId != null) 'employeeId': employeeId,
        },
      );
      return resp.data!
          .cast<Map<String, dynamic>>()
          .map(MonthlyReportRow.fromJson)
          .toList();
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<Uint8List> exportMonthlyReportBytes({
    required int year,
    required int month,
    String? employeeId,
  }) async {
    try {
      final resp = await _dio.get<List<int>>(
        '/api/v1/admin/reports/monthly/export',
        queryParameters: {
          'year': year,
          'month': month,
          if (employeeId != null) 'employeeId': employeeId,
        },
        options: Options(responseType: ResponseType.bytes),
      );
      return Uint8List.fromList(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<PagedResult<AuditLogItem>> getAuditLogs({
    String? action,
    String? entity,
    int page = 1,
    int pageSize = 20,
  }) async {
    try {
      final resp = await _dio.get<Map<String, dynamic>>(
        '/api/v1/admin/audit-logs',
        queryParameters: {
          if (action != null && action.isNotEmpty) 'action': action,
          if (entity != null && entity.isNotEmpty) 'entity': entity,
          'page': page,
          'pageSize': pageSize,
        },
      );
      final data = resp.data!;
      final items = (data['items'] as List<dynamic>)
          .cast<Map<String, dynamic>>()
          .map(AuditLogItem.fromJson)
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
}

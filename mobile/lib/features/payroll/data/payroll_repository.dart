import 'dart:typed_data';
import 'package:dio/dio.dart';
import 'package:hader_mobile/core/network/api_exception.dart';
import 'package:hader_mobile/features/employee/data/attendance_models.dart';
import 'package:hader_mobile/features/payroll/data/payroll_models.dart';

class PayrollRepository {
  final Dio _dio;

  PayrollRepository(this._dio);

  Future<List<PayrollItem>> getMyPayslips() async {
    try {
      final resp = await _dio.get<List<dynamic>>('/api/v1/payroll/me');
      return (resp.data ?? const [])
          .map((e) => PayrollItem.fromJson(e as Map<String, dynamic>))
          .toList();
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<PayrollRule> getRules() async {
    try {
      final resp =
          await _dio.get<Map<String, dynamic>>('/api/v1/admin/payroll/rules');
      return PayrollRule.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<PayrollRule> updateRules(PayrollRule rule) async {
    try {
      final resp = await _dio.put<Map<String, dynamic>>(
        '/api/v1/admin/payroll/rules',
        data: rule.toUpdateJson(),
      );
      return PayrollRule.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<PagedResult<SalaryProfileItem>> getSalaries({
    int page = 1,
    int pageSize = 50,
  }) async {
    try {
      final resp = await _dio.get<Map<String, dynamic>>(
        '/api/v1/admin/payroll/salaries',
        queryParameters: {'page': page, 'pageSize': pageSize},
      );
      final data = resp.data!;
      final raw = (data['items'] as List<dynamic>? ?? const []);
      return PagedResult(
        items: raw
            .map((e) => SalaryProfileItem.fromJson(e as Map<String, dynamic>))
            .toList(),
        page: (data['page'] as num?)?.toInt() ?? 1,
        pageSize: (data['pageSize'] as num?)?.toInt() ?? pageSize,
        totalCount: (data['totalCount'] as num?)?.toInt() ?? raw.length,
        totalPages: (data['totalPages'] as num?)?.toInt() ?? 1,
      );
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<SalaryProfileItem> setSalary({
    required String userId,
    required double baseSalary,
    required String currency,
    required String effectiveFrom,
  }) async {
    try {
      final resp = await _dio.put<Map<String, dynamic>>(
        '/api/v1/admin/payroll/salaries/$userId',
        data: {
          'baseSalary': baseSalary,
          'currency': currency.trim().toUpperCase(),
          'effectiveFrom': effectiveFrom,
        },
      );
      return SalaryProfileItem.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<PayrollRun?> getRun(int year, int month) async {
    try {
      final resp = await _dio.get<Map<String, dynamic>>(
        '/api/v1/admin/payroll/runs/$year/$month',
      );
      return PayrollRun.fromJson(resp.data!);
    } on DioException catch (e) {
      if (e.response?.statusCode == 404) {
        return null;
      }
      throw ApiException.fromDio(e);
    }
  }

  Future<PayrollRun> generateDraft(int year, int month) async {
    try {
      final resp = await _dio.post<Map<String, dynamic>>(
        '/api/v1/admin/payroll/runs/$year/$month/generate',
      );
      return PayrollRun.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<PayrollItem> adjustItem({
    required String itemId,
    required double manualBonus,
    required double manualDeduction,
    String? reason,
  }) async {
    try {
      final resp = await _dio.put<Map<String, dynamic>>(
        '/api/v1/admin/payroll/items/$itemId/adjustment',
        data: {
          'manualBonus': manualBonus,
          'manualDeduction': manualDeduction,
          'reason': reason?.trim(),
        },
      );
      return PayrollItem.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<PayrollRun> lockRun(int year, int month) async {
    try {
      final resp = await _dio.post<Map<String, dynamic>>(
        '/api/v1/admin/payroll/runs/$year/$month/lock',
      );
      return PayrollRun.fromJson(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }

  Future<Uint8List> exportRunExcel(int year, int month) async {
    try {
      final resp = await _dio.get<List<int>>(
        '/api/v1/admin/payroll/runs/$year/$month/export',
        options: Options(responseType: ResponseType.bytes),
      );
      return Uint8List.fromList(resp.data!);
    } on DioException catch (e) {
      throw ApiException.fromDio(e);
    }
  }
}

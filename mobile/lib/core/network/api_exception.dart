import 'package:dio/dio.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';

class ApiException implements Exception {
  final int? statusCode;
  final String errorCode;
  final String message;

  const ApiException({
    this.statusCode,
    required this.errorCode,
    required this.message,
  });

  factory ApiException.fromDio(DioException error) {
    if (error.type == DioExceptionType.connectionError ||
        error.type == DioExceptionType.connectionTimeout ||
        error.type == DioExceptionType.receiveTimeout ||
        error.type == DioExceptionType.sendTimeout) {
      return const ApiException(
        errorCode: 'NO_INTERNET',
        message: 'Network error',
      );
    }

    final response = error.response;
    final status = response?.statusCode;
    final data = response?.data;

    if (data is Map<String, dynamic>) {
      return ApiException(
        statusCode: status,
        errorCode: (data['errorCode'] as String?) ?? 'UNKNOWN_ERROR',
        message: (data['detail'] as String?) ??
            (data['title'] as String?) ??
            'Request failed',
      );
    }

    return ApiException(
      statusCode: status,
      errorCode: 'UNKNOWN_ERROR',
      message: error.message ?? 'Request failed',
    );
  }

  String localizedMessage(AppLocalizations l10n) {
    return switch (errorCode) {
      'NO_INTERNET' => l10n.errNoInternet,
      'INVALID_CREDENTIALS' => l10n.errInvalidCredentials,
      'ACCOUNT_INACTIVE' => l10n.errAccountInactive,
      'ACCOUNT_LOCKED' => l10n.errAccountLocked,
      'DEVICE_NOT_REGISTERED' => l10n.errDeviceNotRegistered,
      'DEVICE_REVOKED' => l10n.errDeviceRevoked,
      'DEVICE_ALREADY_REGISTERED' => l10n.errDeviceAlreadyRegistered,
      'CHALLENGE_EXPIRED' => l10n.errChallengeExpired,
      'CHALLENGE_ALREADY_USED' => l10n.errChallengeUsed,
      'INVALID_SIGNATURE' => l10n.errInvalidSignature,
      'TOKEN_REUSE_DETECTED' => l10n.errTokenReuse,
      'INVALID_RECOVERY_CODE' => l10n.errInvalidRecoveryCode,
      'RECOVERY_NOT_ALLOWED' => l10n.errRecoveryNotAllowed,
      'RATE_LIMIT_EXCEEDED' => l10n.errRateLimited,
      'OUTSIDE_GEOFENCE' => l10n.errOutsideGeofence,
      'MOCK_LOCATION_DETECTED' => l10n.errMockLocation,
      'GPS_ACCURACY_TOO_LOW' => l10n.errGpsAccuracy,
      'OVERLAPPING_LEAVE_REQUEST' => l10n.errOverlappingLeave,
      'INSUFFICIENT_LEAVE_BALANCE' => l10n.errInsufficientBalance,
      'INVALID_FILE_TYPE' => l10n.errInvalidFileType,
      'FILE_TOO_LARGE' => l10n.errFileTooLarge,
      'CONCURRENCY_CONFLICT' => l10n.errConcurrencyConflict,
      'CORRECTION_WINDOW_EXPIRED' => l10n.errCorrectionWindow,
      'PENDING_CORRECTION_EXISTS' => l10n.errPendingCorrectionExists,
      'COMPANY_SUSPENDED' => l10n.errCompanySuspended,
      'COMPANY_DEACTIVATED' => l10n.errCompanyDeactivated,
      'COMPANY_PENDING' => l10n.errCompanyPending,
      'WEB_ONLY_ROLE' => l10n.errWebOnlyRole,
      'ADMIN_LIMIT_REACHED' => l10n.errAdminLimitReached,
      'VALIDATION_ERROR' => message,
      _ => message.isNotEmpty ? message : l10n.errUnknown,
    };
  }
}

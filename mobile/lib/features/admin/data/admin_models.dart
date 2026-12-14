import 'package:hader_mobile/features/auth/data/auth_models.dart';

class DashboardStats {
  final String workDate;
  final int totalActiveEmployees;
  final int presentCount;
  final int lateCount;
  final int absentCount;
  final int checkedOutCount;
  final int missingCheckOutPreviousDaysCount;

  const DashboardStats({
    required this.workDate,
    required this.totalActiveEmployees,
    required this.presentCount,
    required this.lateCount,
    required this.absentCount,
    required this.checkedOutCount,
    required this.missingCheckOutPreviousDaysCount,
  });

  factory DashboardStats.fromJson(Map<String, dynamic> json) {
    return DashboardStats(
      workDate: json['workDate'] as String,
      totalActiveEmployees: json['totalActiveEmployees'] as int,
      presentCount: json['presentCount'] as int,
      lateCount: json['lateCount'] as int,
      absentCount: json['absentCount'] as int,
      checkedOutCount: json['checkedOutCount'] as int,
      missingCheckOutPreviousDaysCount:
          json['missingCheckOutPreviousDaysCount'] as int,
    );
  }
}

class EmployeeListItem {
  final String id;
  final String fullName;
  final String email;
  final String? phone;
  final UserRole role;
  final String? jobTitle;
  final bool isActive;
  final bool mustChangePassword;
  final bool hasActiveDevice;
  final DateTime createdAtUtc;

  const EmployeeListItem({
    required this.id,
    required this.fullName,
    required this.email,
    this.phone,
    required this.role,
    this.jobTitle,
    required this.isActive,
    required this.mustChangePassword,
    required this.hasActiveDevice,
    required this.createdAtUtc,
  });

  factory EmployeeListItem.fromJson(Map<String, dynamic> json) {
    return EmployeeListItem(
      id: json['id'] as String,
      fullName: json['fullName'] as String,
      email: json['email'] as String,
      phone: json['phone'] as String?,
      role: UserRole.fromApi((json['role'] as String?) ?? 'Employee'),
      jobTitle: json['jobTitle'] as String?,
      isActive: json['isActive'] as bool,
      mustChangePassword: json['mustChangePassword'] as bool,
      hasActiveDevice: json['hasActiveDevice'] as bool,
      createdAtUtc: DateTime.parse(json['createdAtUtc'] as String),
    );
  }
}

class EmployeeDeviceInfo {
  final String id;
  final String platform;
  final String model;
  final DateTime registeredAtUtc;

  const EmployeeDeviceInfo({
    required this.id,
    required this.platform,
    required this.model,
    required this.registeredAtUtc,
  });

  factory EmployeeDeviceInfo.fromJson(Map<String, dynamic> json) {
    return EmployeeDeviceInfo(
      id: json['id'] as String,
      platform: json['platform'] as String,
      model: json['model'] as String,
      registeredAtUtc: DateTime.parse(json['registeredAtUtc'] as String),
    );
  }
}

class EmployeeDetail {
  final String id;
  final String fullName;
  final String email;
  final String? phone;
  final UserRole role;
  final String? jobTitle;
  final bool isActive;
  final bool mustChangePassword;
  final DateTime createdAtUtc;
  final DateTime? updatedAtUtc;
  final EmployeeDeviceInfo? activeDevice;

  const EmployeeDetail({
    required this.id,
    required this.fullName,
    required this.email,
    this.phone,
    required this.role,
    this.jobTitle,
    required this.isActive,
    required this.mustChangePassword,
    required this.createdAtUtc,
    this.updatedAtUtc,
    this.activeDevice,
  });

  factory EmployeeDetail.fromJson(Map<String, dynamic> json) {
    return EmployeeDetail(
      id: json['id'] as String,
      fullName: json['fullName'] as String,
      email: json['email'] as String,
      phone: json['phone'] as String?,
      role: UserRole.fromApi((json['role'] as String?) ?? 'Employee'),
      jobTitle: json['jobTitle'] as String?,
      isActive: json['isActive'] as bool,
      mustChangePassword: json['mustChangePassword'] as bool,
      createdAtUtc: DateTime.parse(json['createdAtUtc'] as String),
      updatedAtUtc: json['updatedAtUtc'] != null
          ? DateTime.parse(json['updatedAtUtc'] as String)
          : null,
      activeDevice: json['activeDevice'] != null
          ? EmployeeDeviceInfo.fromJson(
              json['activeDevice'] as Map<String, dynamic>,
            )
          : null,
    );
  }
}

class CompanySettingsModel {
  final String companyName;
  final double officeLatitude;
  final double officeLongitude;
  final int allowedRadiusMeters;
  final int maxAccuracyMeters;
  final String workStartTime;
  final String workEndTime;
  final int lateGraceMinutes;
  final List<int> weekendDays;
  final String timeZoneId;
  final DateTime updatedAtUtc;
  final int correctionMaxDaysBack;

  const CompanySettingsModel({
    required this.companyName,
    required this.officeLatitude,
    required this.officeLongitude,
    required this.allowedRadiusMeters,
    required this.maxAccuracyMeters,
    required this.workStartTime,
    required this.workEndTime,
    required this.lateGraceMinutes,
    required this.weekendDays,
    required this.timeZoneId,
    required this.updatedAtUtc,
    this.correctionMaxDaysBack = 7,
  });

  factory CompanySettingsModel.fromJson(Map<String, dynamic> json) {
    return CompanySettingsModel(
      companyName: json['companyName'] as String,
      officeLatitude: (json['officeLatitude'] as num).toDouble(),
      officeLongitude: (json['officeLongitude'] as num).toDouble(),
      allowedRadiusMeters: json['allowedRadiusMeters'] as int,
      maxAccuracyMeters: json['maxAccuracyMeters'] as int,
      workStartTime: json['workStartTime'] as String,
      workEndTime: json['workEndTime'] as String,
      lateGraceMinutes: json['lateGraceMinutes'] as int,
      weekendDays:
          (json['weekendDays'] as List<dynamic>).map((e) => e as int).toList(),
      timeZoneId: json['timeZoneId'] as String,
      updatedAtUtc: DateTime.parse(json['updatedAtUtc'] as String),
      correctionMaxDaysBack:
          (json['correctionMaxDaysBack'] as num?)?.toInt() ?? 7,
    );
  }
}

class HolidayItem {
  final String id;
  final String date;
  final String name;

  const HolidayItem({required this.id, required this.date, required this.name});

  factory HolidayItem.fromJson(Map<String, dynamic> json) {
    return HolidayItem(
      id: json['id'] as String,
      date: json['date'] as String,
      name: json['name'] as String,
    );
  }
}

class AttendanceAdminItem {
  final String id;
  final String userId;
  final String employeeName;
  final String employeeEmail;
  final String workDate;
  final DateTime? checkInUtc;
  final DateTime? checkOutUtc;
  final int lateMinutes;
  final int? workedMinutes;
  final bool isManuallyEdited;
  final bool isMissingCheckOut;

  const AttendanceAdminItem({
    required this.id,
    required this.userId,
    required this.employeeName,
    required this.employeeEmail,
    required this.workDate,
    this.checkInUtc,
    this.checkOutUtc,
    required this.lateMinutes,
    this.workedMinutes,
    required this.isManuallyEdited,
    required this.isMissingCheckOut,
  });

  factory AttendanceAdminItem.fromJson(Map<String, dynamic> json) {
    return AttendanceAdminItem(
      id: json['id'] as String,
      userId: json['userId'] as String,
      employeeName: json['employeeName'] as String,
      employeeEmail: json['employeeEmail'] as String,
      workDate: json['workDate'] as String,
      checkInUtc: json['checkInUtc'] != null
          ? DateTime.parse(json['checkInUtc'] as String)
          : null,
      checkOutUtc: json['checkOutUtc'] != null
          ? DateTime.parse(json['checkOutUtc'] as String)
          : null,
      lateMinutes: (json['lateMinutes'] as num?)?.toInt() ?? 0,
      workedMinutes: (json['workedMinutes'] as num?)?.toInt(),
      isManuallyEdited: (json['isManuallyEdited'] as bool?) ?? false,
      isMissingCheckOut: (json['isMissingCheckOut'] as bool?) ?? false,
    );
  }
}

class AttendanceDetail {
  final String id;
  final String userId;
  final String employeeName;
  final String employeeEmail;
  final String workDate;
  final DateTime? checkInUtc;
  final DateTime? checkOutUtc;
  final double? checkInLatitude;
  final double? checkInLongitude;
  final double? checkInAccuracyMeters;
  final double? checkInDistanceMeters;
  final double? checkOutLatitude;
  final double? checkOutLongitude;
  final double? checkOutAccuracyMeters;
  final double? checkOutDistanceMeters;
  final int lateMinutes;
  final int? workedMinutes;
  final bool isManuallyEdited;
  final String? manualEditReason;
  final DateTime? lastEditedAtUtc;
  final bool isMissingCheckOut;

  const AttendanceDetail({
    required this.id,
    required this.userId,
    required this.employeeName,
    required this.employeeEmail,
    required this.workDate,
    this.checkInUtc,
    this.checkOutUtc,
    this.checkInLatitude,
    this.checkInLongitude,
    this.checkInAccuracyMeters,
    this.checkInDistanceMeters,
    this.checkOutLatitude,
    this.checkOutLongitude,
    this.checkOutAccuracyMeters,
    this.checkOutDistanceMeters,
    required this.lateMinutes,
    this.workedMinutes,
    required this.isManuallyEdited,
    this.manualEditReason,
    this.lastEditedAtUtc,
    required this.isMissingCheckOut,
  });

  factory AttendanceDetail.fromJson(Map<String, dynamic> json) {
    return AttendanceDetail(
      id: json['id'] as String,
      userId: json['userId'] as String,
      employeeName: json['employeeName'] as String,
      employeeEmail: json['employeeEmail'] as String,
      workDate: json['workDate'] as String,
      checkInUtc: json['checkInUtc'] != null
          ? DateTime.parse(json['checkInUtc'] as String)
          : null,
      checkOutUtc: json['checkOutUtc'] != null
          ? DateTime.parse(json['checkOutUtc'] as String)
          : null,
      checkInLatitude: (json['checkInLatitude'] as num?)?.toDouble(),
      checkInLongitude: (json['checkInLongitude'] as num?)?.toDouble(),
      checkInAccuracyMeters: (json['checkInAccuracyMeters'] as num?)?.toDouble(),
      checkInDistanceMeters: (json['checkInDistanceMeters'] as num?)?.toDouble(),
      checkOutLatitude: (json['checkOutLatitude'] as num?)?.toDouble(),
      checkOutLongitude: (json['checkOutLongitude'] as num?)?.toDouble(),
      checkOutAccuracyMeters:
          (json['checkOutAccuracyMeters'] as num?)?.toDouble(),
      checkOutDistanceMeters:
          (json['checkOutDistanceMeters'] as num?)?.toDouble(),
      lateMinutes: (json['lateMinutes'] as num?)?.toInt() ?? 0,
      workedMinutes: (json['workedMinutes'] as num?)?.toInt(),
      isManuallyEdited: (json['isManuallyEdited'] as bool?) ?? false,
      manualEditReason: json['manualEditReason'] as String?,
      lastEditedAtUtc: json['lastEditedAtUtc'] != null
          ? DateTime.parse(json['lastEditedAtUtc'] as String)
          : null,
      isMissingCheckOut: (json['isMissingCheckOut'] as bool?) ?? false,
    );
  }
}

class MonthlyReportRow {
  final String employeeId;
  final String fullName;
  final String email;
  final String? jobTitle;
  final int expectedWorkingDays;
  final int presentDays;
  final int absentDays;
  final int lateMinutes;
  final int workedMinutes;
  final int missingCheckOutDays;

  const MonthlyReportRow({
    required this.employeeId,
    required this.fullName,
    required this.email,
    this.jobTitle,
    required this.expectedWorkingDays,
    required this.presentDays,
    required this.absentDays,
    required this.lateMinutes,
    required this.workedMinutes,
    required this.missingCheckOutDays,
  });

  factory MonthlyReportRow.fromJson(Map<String, dynamic> json) {
    return MonthlyReportRow(
      employeeId: json['employeeId'] as String,
      fullName: json['fullName'] as String,
      email: json['email'] as String,
      jobTitle: json['jobTitle'] as String?,
      expectedWorkingDays: json['expectedWorkingDays'] as int,
      presentDays: json['presentDays'] as int,
      absentDays: json['absentDays'] as int,
      lateMinutes: json['lateMinutes'] as int,
      workedMinutes: json['workedMinutes'] as int,
      missingCheckOutDays: json['missingCheckOutDays'] as int,
    );
  }
}

class AuditLogItem {
  final String id;
  final String? actorName;
  final String action;
  final String entity;
  final String? entityId;
  final String? oldValue;
  final String? newValue;
  final String? ipAddress;
  final DateTime createdAtUtc;

  const AuditLogItem({
    required this.id,
    this.actorName,
    required this.action,
    required this.entity,
    this.entityId,
    this.oldValue,
    this.newValue,
    this.ipAddress,
    required this.createdAtUtc,
  });

  factory AuditLogItem.fromJson(Map<String, dynamic> json) {
    return AuditLogItem(
      id: json['id'] as String,
      actorName: json['actorName'] as String?,
      action: json['action'] as String,
      entity: json['entity'] as String,
      entityId: json['entityId'] as String?,
      oldValue: json['oldValue'] as String?,
      newValue: json['newValue'] as String?,
      ipAddress: json['ipAddress'] as String?,
      createdAtUtc: DateTime.parse(json['createdAtUtc'] as String),
    );
  }
}

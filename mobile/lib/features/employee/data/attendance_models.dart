class OfficeGeofence {
  final String companyName;
  final double latitude;
  final double longitude;
  final int allowedRadiusMeters;
  final int maxAccuracyMeters;
  final String workStartTime;
  final String workEndTime;
  final int lateGraceMinutes;
  final String timeZoneId;

  const OfficeGeofence({
    required this.companyName,
    required this.latitude,
    required this.longitude,
    required this.allowedRadiusMeters,
    required this.maxAccuracyMeters,
    required this.workStartTime,
    required this.workEndTime,
    required this.lateGraceMinutes,
    required this.timeZoneId,
  });

  factory OfficeGeofence.fromJson(Map<String, dynamic> json) {
    return OfficeGeofence(
      companyName: json['companyName'] as String,
      latitude: (json['latitude'] as num).toDouble(),
      longitude: (json['longitude'] as num).toDouble(),
      allowedRadiusMeters: json['allowedRadiusMeters'] as int,
      maxAccuracyMeters: json['maxAccuracyMeters'] as int,
      workStartTime: json['workStartTime'] as String,
      workEndTime: json['workEndTime'] as String,
      lateGraceMinutes: json['lateGraceMinutes'] as int,
      timeZoneId: json['timeZoneId'] as String,
    );
  }
}

class AttendanceRecord {
  final String id;
  final String workDate;
  final DateTime? checkInUtc;
  final DateTime? checkOutUtc;
  final double? checkInDistanceMeters;
  final double? checkOutDistanceMeters;
  final int lateMinutes;
  final int? workedMinutes;
  final bool isManuallyEdited;
  final bool isMissingCheckOut;

  const AttendanceRecord({
    required this.id,
    required this.workDate,
    this.checkInUtc,
    this.checkOutUtc,
    this.checkInDistanceMeters,
    this.checkOutDistanceMeters,
    required this.lateMinutes,
    this.workedMinutes,
    required this.isManuallyEdited,
    required this.isMissingCheckOut,
  });

  factory AttendanceRecord.fromJson(Map<String, dynamic> json) {
    return AttendanceRecord(
      id: json['id'] as String,
      workDate: json['workDate'] as String,
      checkInUtc: json['checkInUtc'] != null
          ? DateTime.parse(json['checkInUtc'] as String)
          : null,
      checkOutUtc: json['checkOutUtc'] != null
          ? DateTime.parse(json['checkOutUtc'] as String)
          : null,
      checkInDistanceMeters: (json['checkInDistanceMeters'] as num?)?.toDouble(),
      checkOutDistanceMeters:
          (json['checkOutDistanceMeters'] as num?)?.toDouble(),
      lateMinutes: (json['lateMinutes'] as num?)?.toInt() ?? 0,
      workedMinutes: (json['workedMinutes'] as num?)?.toInt(),
      isManuallyEdited: (json['isManuallyEdited'] as bool?) ?? false,
      isMissingCheckOut: (json['isMissingCheckOut'] as bool?) ?? false,
    );
  }
}

class AttendanceStatus {
  final DateTime serverTimeUtc;
  final String timeZoneId;
  final String workDate;
  final bool isHoliday;
  final String? holidayName;
  final bool isWeekend;
  final OfficeGeofence office;
  final AttendanceRecord? today;

  const AttendanceStatus({
    required this.serverTimeUtc,
    required this.timeZoneId,
    required this.workDate,
    required this.isHoliday,
    this.holidayName,
    required this.isWeekend,
    required this.office,
    this.today,
  });

  factory AttendanceStatus.fromJson(Map<String, dynamic> json) {
    return AttendanceStatus(
      serverTimeUtc: DateTime.parse(json['serverTimeUtc'] as String),
      timeZoneId: json['timeZoneId'] as String,
      workDate: json['workDate'] as String,
      isHoliday: (json['isHoliday'] as bool?) ?? false,
      holidayName: json['holidayName'] as String?,
      isWeekend: (json['isWeekend'] as bool?) ?? false,
      office: OfficeGeofence.fromJson(json['office'] as Map<String, dynamic>),
      today: json['today'] != null
          ? AttendanceRecord.fromJson(json['today'] as Map<String, dynamic>)
          : null,
    );
  }
}

class MonthlySummary {
  final int year;
  final int month;
  final int expectedWorkingDays;
  final int presentDays;
  final int absentDays;
  final int lateMinutes;
  final int workedMinutes;
  final int missingCheckOutDays;

  const MonthlySummary({
    required this.year,
    required this.month,
    required this.expectedWorkingDays,
    required this.presentDays,
    required this.absentDays,
    required this.lateMinutes,
    required this.workedMinutes,
    required this.missingCheckOutDays,
  });

  factory MonthlySummary.fromJson(Map<String, dynamic> json) {
    return MonthlySummary(
      year: json['year'] as int,
      month: json['month'] as int,
      expectedWorkingDays: json['expectedWorkingDays'] as int,
      presentDays: json['presentDays'] as int,
      absentDays: json['absentDays'] as int,
      lateMinutes: json['lateMinutes'] as int,
      workedMinutes: json['workedMinutes'] as int,
      missingCheckOutDays: json['missingCheckOutDays'] as int,
    );
  }
}

class PagedResult<T> {
  final List<T> items;
  final int page;
  final int pageSize;
  final int totalCount;
  final int totalPages;

  const PagedResult({
    required this.items,
    required this.page,
    required this.pageSize,
    required this.totalCount,
    required this.totalPages,
  });
}

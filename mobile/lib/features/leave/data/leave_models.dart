import 'package:hader_mobile/core/time/company_time.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';

enum LeaveType {
  annualLeave('AnnualLeave'),
  sickLeave('SickLeave'),
  unpaidLeave('UnpaidLeave'),
  lateArrivalPermission('LateArrivalPermission'),
  earlyExitPermission('EarlyExitPermission');

  const LeaveType(this.apiValue);
  final String apiValue;

  bool get isPermission =>
      this == LeaveType.lateArrivalPermission ||
      this == LeaveType.earlyExitPermission;

  static LeaveType fromApi(String raw) {
    return LeaveType.values.firstWhere(
      (e) => e.apiValue.toLowerCase() == raw.toLowerCase(),
      orElse: () => LeaveType.annualLeave,
    );
  }

  String label(AppLocalizations l10n) => switch (this) {
        LeaveType.annualLeave => l10n.leaveTypeAnnual,
        LeaveType.sickLeave => l10n.leaveTypeSick,
        LeaveType.unpaidLeave => l10n.leaveTypeUnpaid,
        LeaveType.lateArrivalPermission => l10n.leaveTypeLatePerm,
        LeaveType.earlyExitPermission => l10n.leaveTypeEarlyPerm,
      };
}

enum RequestStatus {
  pending('Pending'),
  approved('Approved'),
  rejected('Rejected'),
  cancelled('Cancelled');

  const RequestStatus(this.apiValue);
  final String apiValue;

  static RequestStatus fromApi(String raw) {
    return RequestStatus.values.firstWhere(
      (e) => e.apiValue.toLowerCase() == raw.toLowerCase(),
      orElse: () => RequestStatus.pending,
    );
  }

  String label(AppLocalizations l10n) => switch (this) {
        RequestStatus.pending => l10n.statusPending,
        RequestStatus.approved => l10n.statusApproved,
        RequestStatus.rejected => l10n.statusRejected,
        RequestStatus.cancelled => l10n.statusCancelled,
      };
}

class LeaveBalance {
  final String userId;
  final String employeeName;
  final String employeeEmail;
  final int year;
  final double annualTotalDays;
  final double annualUsedDays;
  final double annualRemainingDays;
  final double sickTotalDays;
  final double sickUsedDays;
  final double sickRemainingDays;

  const LeaveBalance({
    required this.userId,
    required this.employeeName,
    required this.employeeEmail,
    required this.year,
    required this.annualTotalDays,
    required this.annualUsedDays,
    required this.annualRemainingDays,
    required this.sickTotalDays,
    required this.sickUsedDays,
    required this.sickRemainingDays,
  });

  factory LeaveBalance.fromJson(Map<String, dynamic> json) {
    return LeaveBalance(
      userId: json['userId'] as String,
      employeeName: json['employeeName'] as String,
      employeeEmail: json['employeeEmail'] as String,
      year: json['year'] as int,
      annualTotalDays: (json['annualTotalDays'] as num).toDouble(),
      annualUsedDays: (json['annualUsedDays'] as num).toDouble(),
      annualRemainingDays: (json['annualRemainingDays'] as num).toDouble(),
      sickTotalDays: (json['sickTotalDays'] as num).toDouble(),
      sickUsedDays: (json['sickUsedDays'] as num).toDouble(),
      sickRemainingDays: (json['sickRemainingDays'] as num).toDouble(),
    );
  }
}

class LeaveRequestItem {
  final String id;
  final String userId;
  final String employeeName;
  final String employeeEmail;
  final LeaveType type;
  final RequestStatus status;
  final String startDate;
  final String endDate;
  final int? permissionMinutes;
  final double deductedDays;
  final String reason;
  final bool hasAttachment;
  final String? attachmentFileName;
  final String? rejectionReason;
  final DateTime createdAtUtc;
  final DateTime? reviewedAtUtc;

  const LeaveRequestItem({
    required this.id,
    required this.userId,
    required this.employeeName,
    required this.employeeEmail,
    required this.type,
    required this.status,
    required this.startDate,
    required this.endDate,
    this.permissionMinutes,
    required this.deductedDays,
    required this.reason,
    required this.hasAttachment,
    this.attachmentFileName,
    this.rejectionReason,
    required this.createdAtUtc,
    this.reviewedAtUtc,
  });

  factory LeaveRequestItem.fromJson(Map<String, dynamic> json) {
    return LeaveRequestItem(
      id: json['id'] as String,
      userId: json['userId'] as String,
      employeeName: json['employeeName'] as String,
      employeeEmail: json['employeeEmail'] as String,
      type: LeaveType.fromApi(json['type'] as String),
      status: RequestStatus.fromApi(json['status'] as String),
      startDate: json['startDate'] as String,
      endDate: json['endDate'] as String,
      permissionMinutes: (json['permissionMinutes'] as num?)?.toInt(),
      deductedDays: (json['deductedDays'] as num).toDouble(),
      reason: json['reason'] as String,
      hasAttachment: (json['hasAttachment'] as bool?) ?? false,
      attachmentFileName: json['attachmentFileName'] as String?,
      rejectionReason: json['rejectionReason'] as String?,
      createdAtUtc: CompanyTime.parseUtc(json['createdAtUtc'] as String),
      reviewedAtUtc: CompanyTime.tryParseUtc(json['reviewedAtUtc']),
    );
  }
}

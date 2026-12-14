import 'package:hader_mobile/features/leave/data/leave_models.dart';

class CorrectionRequestItem {
  final String id;
  final String userId;
  final String employeeName;
  final String employeeEmail;
  final String? attendanceId;
  final String workDate;
  final DateTime? originalCheckInUtc;
  final DateTime? originalCheckOutUtc;
  final DateTime? proposedCheckInUtc;
  final DateTime? proposedCheckOutUtc;
  final String reason;
  final RequestStatus status;
  final String? rejectionReason;
  final DateTime createdAtUtc;
  final DateTime? reviewedAtUtc;

  const CorrectionRequestItem({
    required this.id,
    required this.userId,
    required this.employeeName,
    required this.employeeEmail,
    this.attendanceId,
    required this.workDate,
    this.originalCheckInUtc,
    this.originalCheckOutUtc,
    this.proposedCheckInUtc,
    this.proposedCheckOutUtc,
    required this.reason,
    required this.status,
    this.rejectionReason,
    required this.createdAtUtc,
    this.reviewedAtUtc,
  });

  factory CorrectionRequestItem.fromJson(Map<String, dynamic> json) {
    return CorrectionRequestItem(
      id: json['id'] as String,
      userId: json['userId'] as String,
      employeeName: json['employeeName'] as String,
      employeeEmail: json['employeeEmail'] as String,
      attendanceId: json['attendanceId'] as String?,
      workDate: json['workDate'] as String,
      originalCheckInUtc: json['originalCheckInUtc'] != null
          ? DateTime.parse(json['originalCheckInUtc'] as String)
          : null,
      originalCheckOutUtc: json['originalCheckOutUtc'] != null
          ? DateTime.parse(json['originalCheckOutUtc'] as String)
          : null,
      proposedCheckInUtc: json['proposedCheckInUtc'] != null
          ? DateTime.parse(json['proposedCheckInUtc'] as String)
          : null,
      proposedCheckOutUtc: json['proposedCheckOutUtc'] != null
          ? DateTime.parse(json['proposedCheckOutUtc'] as String)
          : null,
      reason: json['reason'] as String,
      status: RequestStatus.fromApi(json['status'] as String),
      rejectionReason: json['rejectionReason'] as String?,
      createdAtUtc: DateTime.parse(json['createdAtUtc'] as String),
      reviewedAtUtc: json['reviewedAtUtc'] != null
          ? DateTime.parse(json['reviewedAtUtc'] as String)
          : null,
    );
  }
}

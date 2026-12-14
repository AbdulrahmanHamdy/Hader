enum LateDeductionMode {
  none('None'),
  perMinuteProportional('PerMinuteProportional'),
  fixedPerMinute('FixedPerMinute'),
  graceExcludedProportional('GraceExcludedProportional');

  const LateDeductionMode(this.apiValue);
  final String apiValue;

  static LateDeductionMode fromApi(String? raw) {
    return LateDeductionMode.values.firstWhere(
      (m) => m.apiValue.toLowerCase() == (raw ?? '').toLowerCase(),
      orElse: () => LateDeductionMode.perMinuteProportional,
    );
  }
}

enum PayrollRunStatus {
  draft('Draft'),
  locked('Locked');

  const PayrollRunStatus(this.apiValue);
  final String apiValue;

  static PayrollRunStatus fromApi(String? raw) {
    return PayrollRunStatus.values.firstWhere(
      (s) => s.apiValue.toLowerCase() == (raw ?? '').toLowerCase(),
      orElse: () => PayrollRunStatus.draft,
    );
  }
}

class PayrollRule {
  final double dailyDivisor;
  final double standardDailyHours;
  final LateDeductionMode lateDeductionMode;
  final double lateDeductionValue;
  final double absenceDeductionFactor;
  final double unpaidLeaveDeductionFactor;
  final int overtimeThresholdMinutes;
  final double overtimeRateMultiplier;
  final DateTime updatedAtUtc;

  const PayrollRule({
    required this.dailyDivisor,
    required this.standardDailyHours,
    required this.lateDeductionMode,
    required this.lateDeductionValue,
    required this.absenceDeductionFactor,
    required this.unpaidLeaveDeductionFactor,
    required this.overtimeThresholdMinutes,
    required this.overtimeRateMultiplier,
    required this.updatedAtUtc,
  });

  factory PayrollRule.fromJson(Map<String, dynamic> json) {
    return PayrollRule(
      dailyDivisor: (json['dailyDivisor'] as num?)?.toDouble() ?? 30.0,
      standardDailyHours:
          (json['standardDailyHours'] as num?)?.toDouble() ?? 8.0,
      lateDeductionMode:
          LateDeductionMode.fromApi(json['lateDeductionMode'] as String?),
      lateDeductionValue:
          (json['lateDeductionValue'] as num?)?.toDouble() ?? 1.0,
      absenceDeductionFactor:
          (json['absenceDeductionFactor'] as num?)?.toDouble() ?? 1.0,
      unpaidLeaveDeductionFactor:
          (json['unpaidLeaveDeductionFactor'] as num?)?.toDouble() ?? 1.0,
      overtimeThresholdMinutes:
          (json['overtimeThresholdMinutes'] as num?)?.toInt() ?? 30,
      overtimeRateMultiplier:
          (json['overtimeRateMultiplier'] as num?)?.toDouble() ?? 1.5,
      updatedAtUtc: DateTime.parse(json['updatedAtUtc'] as String),
    );
  }

  Map<String, dynamic> toUpdateJson() => {
        'dailyDivisor': dailyDivisor,
        'standardDailyHours': standardDailyHours,
        'lateDeductionMode': lateDeductionMode.apiValue,
        'lateDeductionValue': lateDeductionValue,
        'absenceDeductionFactor': absenceDeductionFactor,
        'unpaidLeaveDeductionFactor': unpaidLeaveDeductionFactor,
        'overtimeThresholdMinutes': overtimeThresholdMinutes,
        'overtimeRateMultiplier': overtimeRateMultiplier,
      };
}

class SalaryProfileItem {
  final String userId;
  final String employeeName;
  final String employeeEmail;
  final String? jobTitle;
  final double baseSalary;
  final String currency;
  final String? effectiveFrom;
  final DateTime? updatedAtUtc;

  const SalaryProfileItem({
    required this.userId,
    required this.employeeName,
    required this.employeeEmail,
    this.jobTitle,
    required this.baseSalary,
    required this.currency,
    this.effectiveFrom,
    this.updatedAtUtc,
  });

  factory SalaryProfileItem.fromJson(Map<String, dynamic> json) {
    return SalaryProfileItem(
      userId: json['userId'] as String,
      employeeName: (json['employeeName'] as String?) ?? '',
      employeeEmail: (json['employeeEmail'] as String?) ?? '',
      jobTitle: json['jobTitle'] as String?,
      baseSalary: (json['baseSalary'] as num?)?.toDouble() ?? 0.0,
      currency: (json['currency'] as String?) ?? 'EGP',
      effectiveFrom: json['effectiveFrom'] as String?,
      updatedAtUtc: json['updatedAtUtc'] != null
          ? DateTime.parse(json['updatedAtUtc'] as String)
          : null,
    );
  }
}

class PayrollItem {
  final String id;
  final String userId;
  final String employeeName;
  final String employeeEmail;
  final String? jobTitle;
  final int year;
  final int month;
  final PayrollRunStatus runStatus;
  final String currency;
  final double baseSalary;
  final int expectedWorkingDays;
  final int presentDays;
  final double approvedPaidLeaveDays;
  final double unpaidLeaveDays;
  final int absentDays;
  final int effectiveLateMinutes;
  final int overtimeMinutes;
  final double lateDeduction;
  final double absenceDeduction;
  final double unpaidLeaveDeduction;
  final double overtimeAmount;
  final double manualBonus;
  final double manualDeduction;
  final String? manualAdjustmentReason;
  final double netSalary;

  const PayrollItem({
    required this.id,
    required this.userId,
    required this.employeeName,
    required this.employeeEmail,
    this.jobTitle,
    required this.year,
    required this.month,
    required this.runStatus,
    required this.currency,
    required this.baseSalary,
    required this.expectedWorkingDays,
    required this.presentDays,
    required this.approvedPaidLeaveDays,
    required this.unpaidLeaveDays,
    required this.absentDays,
    required this.effectiveLateMinutes,
    required this.overtimeMinutes,
    required this.lateDeduction,
    required this.absenceDeduction,
    required this.unpaidLeaveDeduction,
    required this.overtimeAmount,
    required this.manualBonus,
    required this.manualDeduction,
    this.manualAdjustmentReason,
    required this.netSalary,
  });

  factory PayrollItem.fromJson(Map<String, dynamic> json) {
    return PayrollItem(
      id: json['id'] as String,
      userId: json['userId'] as String,
      employeeName: (json['employeeName'] as String?) ?? '',
      employeeEmail: (json['employeeEmail'] as String?) ?? '',
      jobTitle: json['jobTitle'] as String?,
      year: (json['year'] as num).toInt(),
      month: (json['month'] as num).toInt(),
      runStatus: PayrollRunStatus.fromApi(json['runStatus'] as String?),
      currency: (json['currency'] as String?) ?? 'EGP',
      baseSalary: (json['baseSalary'] as num?)?.toDouble() ?? 0.0,
      expectedWorkingDays: (json['expectedWorkingDays'] as num?)?.toInt() ?? 0,
      presentDays: (json['presentDays'] as num?)?.toInt() ?? 0,
      approvedPaidLeaveDays:
          (json['approvedPaidLeaveDays'] as num?)?.toDouble() ?? 0.0,
      unpaidLeaveDays: (json['unpaidLeaveDays'] as num?)?.toDouble() ?? 0.0,
      absentDays: (json['absentDays'] as num?)?.toInt() ?? 0,
      effectiveLateMinutes: (json['effectiveLateMinutes'] as num?)?.toInt() ?? 0,
      overtimeMinutes: (json['overtimeMinutes'] as num?)?.toInt() ?? 0,
      lateDeduction: (json['lateDeduction'] as num?)?.toDouble() ?? 0.0,
      absenceDeduction: (json['absenceDeduction'] as num?)?.toDouble() ?? 0.0,
      unpaidLeaveDeduction:
          (json['unpaidLeaveDeduction'] as num?)?.toDouble() ?? 0.0,
      overtimeAmount: (json['overtimeAmount'] as num?)?.toDouble() ?? 0.0,
      manualBonus: (json['manualBonus'] as num?)?.toDouble() ?? 0.0,
      manualDeduction: (json['manualDeduction'] as num?)?.toDouble() ?? 0.0,
      manualAdjustmentReason: json['manualAdjustmentReason'] as String?,
      netSalary: (json['netSalary'] as num?)?.toDouble() ?? 0.0,
    );
  }
}

class PayrollRun {
  final String id;
  final int year;
  final int month;
  final PayrollRunStatus status;
  final PayrollRule rulesSnapshot;
  final DateTime generatedAtUtc;
  final DateTime? lockedAtUtc;
  final List<PayrollItem> items;

  const PayrollRun({
    required this.id,
    required this.year,
    required this.month,
    required this.status,
    required this.rulesSnapshot,
    required this.generatedAtUtc,
    this.lockedAtUtc,
    required this.items,
  });

  factory PayrollRun.fromJson(Map<String, dynamic> json) {
    final rawItems = (json['items'] as List<dynamic>? ?? const []);
    return PayrollRun(
      id: json['id'] as String,
      year: (json['year'] as num).toInt(),
      month: (json['month'] as num).toInt(),
      status: PayrollRunStatus.fromApi(json['status'] as String?),
      rulesSnapshot:
          PayrollRule.fromJson(json['rulesSnapshot'] as Map<String, dynamic>),
      generatedAtUtc: DateTime.parse(json['generatedAtUtc'] as String),
      lockedAtUtc: json['lockedAtUtc'] != null
          ? DateTime.parse(json['lockedAtUtc'] as String)
          : null,
      items: rawItems
          .map((e) => PayrollItem.fromJson(e as Map<String, dynamic>))
          .toList(),
    );
  }
}

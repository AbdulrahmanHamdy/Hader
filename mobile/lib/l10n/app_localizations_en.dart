// ignore: unused_import
import 'package:intl/intl.dart' as intl;

import 'app_localizations.dart';

// ignore_for_file: type=lint

/// The translations for English (`en`).
class AppLocalizationsEn extends AppLocalizations {
  AppLocalizationsEn([String locale = 'en']) : super(locale);

  @override
  String get appTitle => 'Hader';

  @override
  String get appSubtitle => 'Company Attendance System';

  @override
  String get languageArabic => 'العربية';

  @override
  String get languageEnglish => 'English';

  @override
  String get themeSystem => 'System';

  @override
  String get themeLight => 'Light';

  @override
  String get themeDark => 'Dark';

  @override
  String get loginTitle => 'Sign In';

  @override
  String get loginSubtitle => 'Enter your email and password to continue';

  @override
  String get emailLabel => 'Email';

  @override
  String get passwordLabel => 'Password';

  @override
  String get signInButton => 'Sign In';

  @override
  String get biometricSignInButton => 'Sign In with Biometrics';

  @override
  String biometricQuickHint(String email) {
    return 'Bound to $email';
  }

  @override
  String get useAnotherAccount => 'Use another account';

  @override
  String get adminRecoveryLink => 'Lost phone? Admin recovery';

  @override
  String get recoveryTitle => 'Admin Account Recovery';

  @override
  String get recoverySubtitle =>
      'Enter your admin credentials and a one-time recovery code to unlink the lost device.';

  @override
  String get recoveryCodeLabel => 'Recovery Code';

  @override
  String get recoverySubmitButton => 'Recover & Register New Device';

  @override
  String get changePasswordTitle => 'Change Password';

  @override
  String get changePasswordForcedSubtitle =>
      'For your security, you must change your temporary password before continuing.';

  @override
  String get currentPasswordLabel => 'Current Password';

  @override
  String get newPasswordLabel => 'New Password';

  @override
  String get confirmPasswordLabel => 'Confirm New Password';

  @override
  String get passwordRulesHint =>
      'At least 8 chars with uppercase, lowercase, digit, and special character.';

  @override
  String get savePasswordButton => 'Save Password';

  @override
  String get registerDeviceTitle => 'Register This Device';

  @override
  String get registerDeviceSubtitle =>
      'A cryptographic key is generated inside your phone\'s secure hardware and bound to your biometrics. No biometric data ever leaves your device.';

  @override
  String get registerDeviceButton => 'Generate Key & Verify Biometrics';

  @override
  String get biometricPromptTitle => 'Biometric Verification';

  @override
  String get biometricPromptLogin => 'Verify your identity to sign in to Hader';

  @override
  String get biometricPromptRegister =>
      'Verify your identity to activate this device';

  @override
  String get biometricPromptCheckIn => 'Verify your identity to check in';

  @override
  String get biometricPromptCheckOut => 'Verify your identity to check out';

  @override
  String get cancelLabel => 'Cancel';

  @override
  String get biometricBlockedTitle => 'Biometrics Required';

  @override
  String get biometricNoHardware =>
      'This device does not support the strong biometric hardware required by Hader.';

  @override
  String get biometricNoneEnrolled =>
      'Please enroll a fingerprint or Face ID in your device settings first.';

  @override
  String get biometricUnavailable =>
      'Biometric authentication is currently unavailable on this device.';

  @override
  String get biometricKeyInvalidated =>
      'Your device biometrics changed, invalidating the security key. Ask an Admin to reset your device.';

  @override
  String get biometricCancelled => 'Biometric verification was cancelled.';

  @override
  String get biometricLockout =>
      'Biometrics temporarily locked due to too many attempts. Try again later.';

  @override
  String get retryCheck => 'Re-check';

  @override
  String get logoutButton => 'Sign Out';

  @override
  String get employeeHomeTitle => 'Employee Portal';

  @override
  String get adminHomeTitle => 'Admin Dashboard';

  @override
  String welcomeUser(String name) {
    return 'Welcome, $name';
  }

  @override
  String get phasePlaceholderNotice =>
      'Signed in and device verified. Full portal screens will be added in the next phase.';

  @override
  String get validationRequired => 'This field is required';

  @override
  String get validationInvalidEmail => 'Enter a valid email address';

  @override
  String get validationPasswordMismatch => 'Passwords do not match';

  @override
  String get validationWeakPassword =>
      'Password does not meet security requirements';

  @override
  String get errNoInternet => 'No internet connection. Check your network.';

  @override
  String get errInvalidCredentials => 'Invalid email or password.';

  @override
  String get errAccountInactive => 'This account has been deactivated.';

  @override
  String get errAccountLocked =>
      'Account temporarily locked due to too many failed attempts.';

  @override
  String get errDeviceNotRegistered =>
      'No active device is registered for this account.';

  @override
  String get errDeviceRevoked => 'This device was revoked by an Admin.';

  @override
  String get errDeviceAlreadyRegistered =>
      'Another device is already registered. Ask an Admin to reset it.';

  @override
  String get errChallengeExpired =>
      'Security challenge expired. Please try again.';

  @override
  String get errChallengeUsed => 'This challenge was already used.';

  @override
  String get errInvalidSignature => 'Biometric signature verification failed.';

  @override
  String get errTokenReuse =>
      'Session security violation detected. Please sign in again.';

  @override
  String get errInvalidRecoveryCode => 'Invalid or already used recovery code.';

  @override
  String get errRecoveryNotAllowed =>
      'Recovery codes are only available for Admin accounts.';

  @override
  String get errRateLimited => 'Too many attempts. Please wait a minute.';

  @override
  String get errOutsideGeofence =>
      'You are outside the allowed office geofence.';

  @override
  String get errMockLocation =>
      'Mock location detected. Disable GPS spoofing apps.';

  @override
  String get errGpsAccuracy =>
      'GPS accuracy is too poor right now. Move to an open area.';

  @override
  String get errUnknown => 'An unexpected error occurred. Please try again.';

  @override
  String get navToday => 'Today';

  @override
  String get navHistory => 'History';

  @override
  String get navAccount => 'Account';

  @override
  String get checkInButton => 'Check In';

  @override
  String get checkOutButton => 'Check Out';

  @override
  String get refreshLocationButton => 'Refresh Location & Status';

  @override
  String insideOfficeStatus(String distance, int radius) {
    return 'Inside office range ($distance m / $radius m allowed)';
  }

  @override
  String outsideOfficeDisabledMsg(String distance, int radius) {
    return 'You are outside the office ($distance m, limit $radius m). You can still view history, but check-in/out is disabled.';
  }

  @override
  String gpsPoorDisabledMsg(String accuracy, int maxAccuracy) {
    return 'GPS accuracy ($accuracy m) is worse than the limit ($maxAccuracy m). Move to an open area and retry.';
  }

  @override
  String get mockLocationDisabledMsg =>
      'Mock location detected on this device. Check-in and check-out are disabled.';

  @override
  String get locationServiceDisabledMsg =>
      'Location services (GPS) are turned off. Enable GPS to check in or out.';

  @override
  String get locationPermissionDeniedMsg =>
      'Location permission is required to verify you are inside the office during check-in/out.';

  @override
  String get openSettingsButton => 'Open Settings';

  @override
  String get grantLocationButton => 'Allow Location';

  @override
  String get todayAttendanceTitle => 'Today\'s Attendance';

  @override
  String get notCheckedInYet => 'You have not checked in today yet';

  @override
  String get checkedInLabel => 'Checked In';

  @override
  String get checkedOutLabel => 'Checked Out';

  @override
  String get lateLabel => 'Late';

  @override
  String get workedLabel => 'Worked';

  @override
  String minutesShort(int mins) {
    return '${mins}m';
  }

  @override
  String hoursMinutesFormat(int hours, int mins) {
    return '${hours}h ${mins}m';
  }

  @override
  String holidayBanner(String name) {
    return 'Official Holiday: $name';
  }

  @override
  String get weekendBanner => 'Weekend day';

  @override
  String get manuallyEditedBadge => 'Manually edited';

  @override
  String get missingCheckOutBadge => 'Missing check-out';

  @override
  String get checkInSuccessMsg => 'Checked in successfully';

  @override
  String get checkOutSuccessMsg => 'Checked out successfully';

  @override
  String get monthlySummaryTitle => 'Monthly Summary';

  @override
  String get presentDaysLabel => 'Present';

  @override
  String get absentDaysLabel => 'Absent';

  @override
  String get totalLateLabel => 'Late';

  @override
  String get totalWorkedLabel => 'Worked';

  @override
  String get missingCheckOutDaysLabel => 'Missing Out';

  @override
  String get attendanceHistoryTitle => 'Attendance History';

  @override
  String get filterDateRange => 'Filter Dates';

  @override
  String get clearFilter => 'Clear Filter';

  @override
  String get noRecordsFound => 'No attendance records for this period';

  @override
  String get loadMoreButton => 'Load More';

  @override
  String get changeOwnPasswordTitle => 'Change Password';

  @override
  String get passwordChangedSuccess => 'Password updated successfully';

  @override
  String get accountInfoTitle => 'Account Info';

  @override
  String get jobTitleLabel => 'Job Title';

  @override
  String get workScheduleLabel => 'Work Hours';

  @override
  String get adminNavDashboard => 'Dashboard';

  @override
  String get adminNavEmployees => 'Employees';

  @override
  String get adminNavAttendance => 'Attendance';

  @override
  String get adminNavSettings => 'Settings';

  @override
  String get presentTodayLabel => 'Present Today';

  @override
  String get lateTodayLabel => 'Late Today';

  @override
  String get absentTodayLabel => 'Absent Today';

  @override
  String get checkedOutTodayLabel => 'Checked Out';

  @override
  String get missingPrevCheckOutLabel => 'Missing Check-Out (Prev Days)';

  @override
  String activeEmployeesTotal(int count) {
    return 'Total Active Employees: $count';
  }

  @override
  String get quickActionsTitle => 'Reports & Compliance';

  @override
  String get monthlyReportsButton => 'Monthly Reports & Excel Export';

  @override
  String get auditLogsButton => 'Audit Log Viewer';

  @override
  String get recoveryCodesButton => 'Generate Admin Recovery Codes';

  @override
  String get recoveryCodesDialogTitle => 'One-Time Recovery Codes';

  @override
  String get recoveryCodesWarning =>
      'Save these codes securely now. They will not be shown again, and each code works once if you lose your phone.';

  @override
  String get copyAllButton => 'Copy All';

  @override
  String get copiedToClipboard => 'Copied to clipboard';

  @override
  String get searchEmployeesHint => 'Search by name, email, or title...';

  @override
  String get allFilter => 'All';

  @override
  String get activeOnly => 'Active';

  @override
  String get inactiveOnly => 'Inactive';

  @override
  String get createEmployeeTitle => 'Add Employee';

  @override
  String get editEmployeeTitle => 'Edit Employee';

  @override
  String get fullNameLabel => 'Full Name';

  @override
  String get phoneLabel => 'Phone';

  @override
  String get roleLabel => 'Role';

  @override
  String get roleEmployee => 'Employee';

  @override
  String get roleAdmin => 'Admin';

  @override
  String get temporaryPasswordLabel => 'Temporary Password';

  @override
  String get saveButton => 'Save';

  @override
  String get activeStatusLabel => 'Account Active';

  @override
  String get deviceBoundLabel => 'Device Bound';

  @override
  String get noDeviceBoundLabel => 'No Device';

  @override
  String get mustChangePasswordBadge => 'Password change required';

  @override
  String get resetPasswordButton => 'Reset Password';

  @override
  String get resetDeviceButton => 'Reset Registered Device';

  @override
  String get resetDeviceConfirm =>
      'This will revoke the employee\'s registered device and terminate all sessions immediately. Continue?';

  @override
  String get confirmButton => 'Confirm';

  @override
  String get actionSuccessMsg => 'Action completed successfully';

  @override
  String get officeLocationTitle => 'Office Location Picker';

  @override
  String get officeLocationHint =>
      'Tap on the map to set the office pin or use your current GPS position.';

  @override
  String get useCurrentLocationButton => 'Use My Current Location';

  @override
  String get latitudeLabel => 'Latitude';

  @override
  String get longitudeLabel => 'Longitude';

  @override
  String get allowedRadiusLabel => 'Allowed Radius (meters)';

  @override
  String get maxAccuracyLabel => 'Max GPS Accuracy (meters)';

  @override
  String get companyNameLabel => 'Company Name';

  @override
  String get workStartLabel => 'Work Start';

  @override
  String get workEndLabel => 'Work End';

  @override
  String get lateGraceLabel => 'Late Grace (minutes)';

  @override
  String get weekendDaysLabel => 'Weekend Days';

  @override
  String get timeZoneLabel => 'Time Zone';

  @override
  String get saveSettingsButton => 'Save Company Settings';

  @override
  String get holidaysTitle => 'Official Holidays';

  @override
  String get addHolidayButton => 'Add Holiday';

  @override
  String get holidayNameLabel => 'Holiday Name';

  @override
  String get holidayDateLabel => 'Holiday Date';

  @override
  String get filterByEmployee => 'Filter by Employee';

  @override
  String get allEmployees => 'All Employees';

  @override
  String get missingCheckOutOnly => 'Missing check-out only';

  @override
  String get attendanceDetailsTitle => 'Attendance Record Details';

  @override
  String get checkInDistanceLabel => 'Check-in Distance';

  @override
  String get checkOutDistanceLabel => 'Check-out Distance';

  @override
  String get manualCorrectionTitle => 'Manual Correction';

  @override
  String get manualEditReasonLabel => 'Reason (mandatory)';

  @override
  String get manualEditReasonMin =>
      'Enter a clear reason of at least 5 characters';

  @override
  String get pickCheckInTime => 'Set Check-In Time';

  @override
  String get pickCheckOutTime => 'Set Check-Out Time';

  @override
  String get exportExcelButton => 'Export Excel';

  @override
  String get auditActionLabel => 'Action';

  @override
  String get auditEntityLabel => 'Entity';

  @override
  String get errOverlappingLeave =>
      'This request overlaps an existing pending or approved request.';

  @override
  String get errInsufficientBalance =>
      'Insufficient leave balance for this request.';

  @override
  String get errInvalidFileType =>
      'Unsupported file type. Only PDF, JPG, or PNG are allowed.';

  @override
  String get errFileTooLarge => 'File size exceeds the 5 MB limit.';

  @override
  String get errConcurrencyConflict =>
      'This record was modified elsewhere. Refresh and try again.';

  @override
  String get navLeaves => 'Leaves';

  @override
  String get leaveManagementTitle => 'Leave & Permission Requests';

  @override
  String get leaveBalancesTab => 'Balances';

  @override
  String get leaveRequestsTab => 'Requests';

  @override
  String get annualLeaveBalance => 'Annual Leave';

  @override
  String get sickLeaveBalance => 'Sick Leave';

  @override
  String remainingOfTotal(String remaining, String total) {
    return '$remaining / $total days left';
  }

  @override
  String get newLeaveRequestButton => 'New Request';

  @override
  String get leaveTypeLabel => 'Request Type';

  @override
  String get leaveTypeAnnual => 'Annual Leave';

  @override
  String get leaveTypeSick => 'Sick Leave';

  @override
  String get leaveTypeUnpaid => 'Unpaid Leave';

  @override
  String get leaveTypeLatePerm => 'Late Arrival Permission';

  @override
  String get leaveTypeEarlyPerm => 'Early Exit Permission';

  @override
  String get statusPending => 'Pending';

  @override
  String get statusApproved => 'Approved';

  @override
  String get statusRejected => 'Rejected';

  @override
  String get statusCancelled => 'Cancelled';

  @override
  String get startDateLabel => 'From Date';

  @override
  String get endDateLabel => 'To Date';

  @override
  String get permissionDateLabel => 'Date';

  @override
  String get permissionMinutesLabel => 'Duration (minutes)';

  @override
  String get reasonLabel => 'Reason';

  @override
  String get attachFileButton => 'Attach File (PDF/JPG/PNG, max 5 MB)';

  @override
  String get viewAttachmentButton => 'View Attachment';

  @override
  String get cancelRequestButton => 'Cancel Request';

  @override
  String get approveButton => 'Approve';

  @override
  String get rejectButton => 'Reject';

  @override
  String get rejectionReasonLabel => 'Rejection Reason (mandatory)';

  @override
  String get cancelApprovedLeaveButton => 'Cancel Approved & Restore Balance';

  @override
  String get setBalanceTitle => 'Set Leave Balance';

  @override
  String get annualTotalDaysLabel => 'Total Annual Days';

  @override
  String get sickTotalDaysLabel => 'Total Sick Days';

  @override
  String get noLeaveRequestsFound => 'No leave or permission requests found';

  @override
  String deductedDaysSummary(String days) {
    return 'Deducted days: $days';
  }

  @override
  String get errCorrectionWindow =>
      'This date is outside the allowed correction window.';

  @override
  String get errPendingCorrectionExists =>
      'A pending correction request already exists for this date.';

  @override
  String get correctionRequestsTitle => 'Attendance Corrections';

  @override
  String get newCorrectionButton => 'Request Correction';

  @override
  String get originalTimesLabel => 'Original';

  @override
  String get proposedTimesLabel => 'Proposed';

  @override
  String get noCorrectionsFound => 'No attendance correction requests found';

  @override
  String get correctionWindowDaysLabel => 'Correction Request Window (days)';

  @override
  String get selectAtLeastOneTime =>
      'Select at least a proposed check-in or check-out time';

  @override
  String get notificationsTitle => 'Notifications';

  @override
  String get markAllReadButton => 'Mark all read';

  @override
  String get noNotificationsFound => 'No notifications yet';

  @override
  String get unreadBadgeLabel => 'Unread';

  @override
  String get remindersCardTitle => 'Daily Check-in/Check-out Reminders';

  @override
  String get remindersEnabledLabel => 'Enable local shift reminders';

  @override
  String get remindersEnabledSubtitle =>
      'Skips weekends, holidays, and approved leave';

  @override
  String get remindersSyncedMessage => 'Reminders synced with your schedule';

  @override
  String get syncRemindersNowButton => 'Sync Reminders Now';

  @override
  String get reminderCheckInTitle => 'Hader Check-In Reminder';

  @override
  String get reminderCheckInBody =>
      'Work shift is starting soon. Don\'t forget to check in at the office.';

  @override
  String get reminderCheckOutTitle => 'Hader Check-Out Reminder';

  @override
  String get reminderCheckOutBody =>
      'Work shift is ending. Don\'t forget to check out before leaving.';

  @override
  String get announcementsTitle => 'Announcements';

  @override
  String get newAnnouncementButton => 'New Announcement';

  @override
  String get editAnnouncementTitle => 'Edit Announcement';

  @override
  String get announcementTitleLabel => 'Title';

  @override
  String get announcementBodyLabel => 'Message';

  @override
  String get pinAnnouncementLabel => 'Pin to top';

  @override
  String get pinnedBadge => 'Pinned';

  @override
  String get expiryDateLabel => 'Expiry Date (optional)';

  @override
  String get noExpiryLabel => 'No expiry';

  @override
  String get clearExpiryButton => 'Clear expiry';

  @override
  String get attachImageButton => 'Attach Image (JPG/PNG, max 5 MB)';

  @override
  String get removeImageLabel => 'Remove current image';

  @override
  String get expiredBadge => 'Expired';

  @override
  String get noAnnouncementsFound => 'No announcements available';

  @override
  String get deleteAnnouncementConfirm =>
      'Delete this announcement permanently?';

  @override
  String get markAsReadButton => 'Mark as read';

  @override
  String unreadAnnouncementsCount(int count) {
    return '$count unread';
  }

  @override
  String get saveAnnouncementButton => 'Publish';

  @override
  String get deleteAnnouncementButton => 'Delete';

  @override
  String get payrollTitle => 'Payroll & Salaries';

  @override
  String get myPayslipsTitle => 'My Payslips';

  @override
  String get payrollRunsTab => 'Monthly Runs';

  @override
  String get payrollSalariesTab => 'Salaries';

  @override
  String get payrollRulesTab => 'Rules';

  @override
  String get generateDraftButton => 'Generate / Refresh Draft';

  @override
  String get lockMonthButton => 'Lock Month Permanently';

  @override
  String get lockMonthConfirm =>
      'Once locked, this month\'s payslips cannot be modified even if settings or attendance change later. Continue?';

  @override
  String get exportPayrollButton => 'Export Excel';

  @override
  String get draftBadge => 'Draft';

  @override
  String get lockedBadge => 'Locked';

  @override
  String get noPayrollRunYet => 'No payroll generated for this month yet';

  @override
  String get noPayslipsFound => 'No finalized payslips available yet';

  @override
  String get baseSalaryLabel => 'Base Salary';

  @override
  String get netSalaryLabel => 'Net Salary';

  @override
  String get currencyLabel => 'Currency';

  @override
  String get effectiveFromLabel => 'Effective From';

  @override
  String get editSalaryTitle => 'Set Employee Salary';

  @override
  String get adjustBonusDeductionButton => 'Adjust Bonus / Deduction';

  @override
  String get manualBonusLabel => 'Manual Bonus';

  @override
  String get manualDeductionLabel => 'Manual Deduction';

  @override
  String get adjustmentReasonLabel => 'Adjustment Reason (required if > 0)';

  @override
  String get lateDeductionLabel => 'Late Deduction';

  @override
  String get absenceDeductionLabel => 'Absence Deduction';

  @override
  String get unpaidLeaveDeductionLabel => 'Unpaid Leave Deduction';

  @override
  String get overtimeAmountLabel => 'Overtime Amount';

  @override
  String get dailyDivisorLabel => 'Daily Divisor (days/month)';

  @override
  String get standardDailyHoursLabel => 'Standard Daily Hours';

  @override
  String get lateDeductionModeLabel => 'Late Deduction Mode';

  @override
  String get lateDeductionValueLabel => 'Late Deduction Rate / Factor';

  @override
  String get absenceFactorLabel => 'Absence Day Multiplier';

  @override
  String get unpaidLeaveFactorLabel => 'Unpaid Leave Multiplier';

  @override
  String get overtimeThresholdLabel => 'Overtime Threshold (mins/day)';

  @override
  String get overtimeMultiplierLabel => 'Overtime Rate Multiplier';

  @override
  String get saveRulesButton => 'Save Payroll Rules';

  @override
  String get rulesSavedMessage => 'Payroll rules saved';

  @override
  String get lateModeNone => 'No late deduction';

  @override
  String get lateModeProportional => 'Proportional per minute';

  @override
  String get lateModeFixed => 'Fixed amount per minute';

  @override
  String get lateModeGraceExcluded => 'Proportional after grace minutes';

  @override
  String get yearLabel => 'Year';

  @override
  String get monthLabel => 'Month';

  @override
  String get adminNavRequests => 'Requests';

  @override
  String get addOrCorrectAttendanceButton => 'Add / Correct';

  @override
  String get selectEmployeeLabel => 'Employee';

  @override
  String get requestApprovedMsg => 'Request approved';

  @override
  String get requestRejectedMsg => 'Request rejected';

  @override
  String get clearTimeLabel => 'Clear';

  @override
  String get errCompanySuspended =>
      'Your company account is currently suspended. Contact platform support.';

  @override
  String get errCompanyDeactivated =>
      'Your company account has been deactivated.';

  @override
  String get errCompanyPending =>
      'Company registration is still pending approval.';

  @override
  String get errWebOnlyRole =>
      'Platform Super Admin accounts must sign in through the web portal.';

  @override
  String get errAdminLimitReached =>
      'Each company is limited to two administrator accounts.';
}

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
}

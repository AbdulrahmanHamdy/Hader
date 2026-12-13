// ignore: unused_import
import 'package:intl/intl.dart' as intl;

import 'app_localizations.dart';

// ignore_for_file: type=lint

/// The translations for Arabic (`ar`).
class AppLocalizationsAr extends AppLocalizations {
  AppLocalizationsAr([String locale = 'ar']) : super(locale);

  @override
  String get appTitle => 'حاضر';

  @override
  String get appSubtitle => 'نظام حضور وانصراف الشركة';

  @override
  String get languageArabic => 'العربية';

  @override
  String get languageEnglish => 'English';

  @override
  String get themeSystem => 'تلقائي';

  @override
  String get themeLight => 'فاتح';

  @override
  String get themeDark => 'داكن';

  @override
  String get loginTitle => 'تسجيل الدخول';

  @override
  String get loginSubtitle => 'أدخل بريدك الإلكتروني وكلمة المرور للمتابعة';

  @override
  String get emailLabel => 'البريد الإلكتروني';

  @override
  String get passwordLabel => 'كلمة المرور';

  @override
  String get signInButton => 'تسجيل الدخول';

  @override
  String get biometricSignInButton => 'الدخول بالبصمة';

  @override
  String biometricQuickHint(String email) {
    return 'هذا الجهاز مربوط بحساب $email';
  }

  @override
  String get useAnotherAccount => 'استخدام حساب آخر';

  @override
  String get adminRecoveryLink => 'فقدت الهاتف؟ استرداد حساب المسؤول';

  @override
  String get recoveryTitle => 'استرداد حساب المسؤول';

  @override
  String get recoverySubtitle =>
      'أدخل بيانات المسؤول وأحد رموز الاسترداد ذات الاستخدام الواحد لإلغاء ربط الهاتف المفقود.';

  @override
  String get recoveryCodeLabel => 'رمز الاسترداد';

  @override
  String get recoverySubmitButton => 'استرداد وربط جهاز جديد';

  @override
  String get changePasswordTitle => 'تغيير كلمة المرور';

  @override
  String get changePasswordForcedSubtitle =>
      'لأمانك، يجب تغيير كلمة المرور المؤقتة قبل متابعة التسجيل.';

  @override
  String get currentPasswordLabel => 'كلمة المرور الحالية';

  @override
  String get newPasswordLabel => 'كلمة المرور الجديدة';

  @override
  String get confirmPasswordLabel => 'تأكيد كلمة المرور الجديدة';

  @override
  String get passwordRulesHint =>
      '8 أحرف على الأقل، تشمل حرفاً كبيراً وصغيراً ورقماً ورمزاً خاصاً.';

  @override
  String get savePasswordButton => 'حفظ كلمة المرور';

  @override
  String get registerDeviceTitle => 'ربط هذا الجهاز';

  @override
  String get registerDeviceSubtitle =>
      'يتم إنشاء مفتاح تشفير داخل شريحة الأمان بالهاتف ومربوط ببصمتك. لا تغادر بيانات البصمة هاتفك مطلقاً.';

  @override
  String get registerDeviceButton => 'إنشاء المفتاح والتحقق بالبصمة';

  @override
  String get biometricPromptTitle => 'التحقق بالبصمة';

  @override
  String get biometricPromptLogin => 'أكد هويتك لتسجيل الدخول إلى حاضر';

  @override
  String get biometricPromptRegister => 'أكد هويتك لتفعيل ربط هذا الجهاز';

  @override
  String get biometricPromptCheckIn => 'أكد هويتك لتسجيل الحضور';

  @override
  String get biometricPromptCheckOut => 'أكد هويتك لتسجيل الانصراف';

  @override
  String get cancelLabel => 'إلغاء';

  @override
  String get biometricBlockedTitle => 'البصمة مطلوبة';

  @override
  String get biometricNoHardware =>
      'هذا الهاتف لا يدعم المصادقة البيومترية القوية المطلوبة لاستخدام حاضر.';

  @override
  String get biometricNoneEnrolled =>
      'يرجى تفعيل بصمة الإصبع أو الوجه في إعدادات الهاتف أولاً للمتابعة.';

  @override
  String get biometricUnavailable =>
      'المصادقة البيومترية غير متاحة حالياً على هذا الجهاز.';

  @override
  String get biometricKeyInvalidated =>
      'تم تغيير البصمات المسجلة على الهاتف مما أدى لإلغاء مفتاح الأمان. يرجى التواصل مع المسؤول لإعادة ضبط جهازك.';

  @override
  String get biometricCancelled => 'تم إلغاء التحقق بالبصمة.';

  @override
  String get biometricLockout =>
      'تم قفل البصمة مؤقتاً لكثرة المحاولات. حاول لاحقاً.';

  @override
  String get retryCheck => 'إعادة الفحص';

  @override
  String get logoutButton => 'تسجيل الخروج';

  @override
  String get employeeHomeTitle => 'بوابة الموظف';

  @override
  String get adminHomeTitle => 'لوحة تحكم المسؤول';

  @override
  String welcomeUser(String name) {
    return 'مرحباً، $name';
  }

  @override
  String get phasePlaceholderNotice =>
      'تم تسجيل الدخول وربط الجهاز بنجاح. سيتم استكمال شاشات هذه البوابة في المرحلة القادمة.';

  @override
  String get validationRequired => 'هذا الحقل مطلوب';

  @override
  String get validationInvalidEmail => 'يرجى إدخال بريد إلكتروني صحيح';

  @override
  String get validationPasswordMismatch => 'كلمتا المرور غير متطابقتين';

  @override
  String get validationWeakPassword => 'كلمة المرور لا تستوفي شروط الأمان';

  @override
  String get errNoInternet => 'لا يوجد اتصال بالإنترنت. يرجى التحقق من الشبكة.';

  @override
  String get errInvalidCredentials =>
      'البريد الإلكتروني أو كلمة المرور غير صحيحة.';

  @override
  String get errAccountInactive => 'تم إيقاف هذا الحساب. تواصل مع المسؤول.';

  @override
  String get errAccountLocked =>
      'تم قفل الحساب مؤقتاً لكثرة المحاولات الفاشلة.';

  @override
  String get errDeviceNotRegistered => 'لا يوجد جهاز مفعل مربوط بهذا الحساب.';

  @override
  String get errDeviceRevoked => 'تم إلغاء ربط هذا الجهاز من قبل المسؤول.';

  @override
  String get errDeviceAlreadyRegistered =>
      'يوجد جهاز آخر مربوط بالفعل. اطلب من المسؤول إعادة الضبط.';

  @override
  String get errChallengeExpired =>
      'انتهت صلاحية التحدي الأمني. حاول مرة أخرى.';

  @override
  String get errChallengeUsed => 'تم استخدام هذا التحدي بالفعل.';

  @override
  String get errInvalidSignature => 'فشل التحقق من التوقيع البيومتري.';

  @override
  String get errTokenReuse =>
      'تم رصد استخدام غير مصرح به للجلسة. يرجى تسجيل الدخول مجدداً.';

  @override
  String get errInvalidRecoveryCode =>
      'رمز الاسترداد غير صحيح أو مستخدم من قبل.';

  @override
  String get errRecoveryNotAllowed =>
      'رموز الاسترداد متاحة لحسابات المسؤولين فقط.';

  @override
  String get errRateLimited => 'محاولات كثيرة جداً. يرجى الانتظار دقيقة.';

  @override
  String get errOutsideGeofence => 'أنت خارج نطاق موقع الشركة المسموح به.';

  @override
  String get errMockLocation =>
      'تم اكتشاف موقع وهمي. يرجى إيقاف تطبيقات تزييف الموقع.';

  @override
  String get errGpsAccuracy =>
      'دقة GPS غير كافية حالياً. تحرك لمكان مكشوف وحاول مجدداً.';

  @override
  String get errUnknown => 'حدث خطأ غير متوقع. حاول مرة أخرى.';

  @override
  String get navToday => 'اليوم';

  @override
  String get navHistory => 'السجل';

  @override
  String get navAccount => 'الحساب';

  @override
  String get checkInButton => 'تسجيل حضور';

  @override
  String get checkOutButton => 'تسجيل انصراف';

  @override
  String get refreshLocationButton => 'تحديث الموقع والحالة';

  @override
  String insideOfficeStatus(String distance, int radius) {
    return 'داخل نطاق المكتب ($distance م / المسموح $radius م)';
  }

  @override
  String outsideOfficeDisabledMsg(String distance, int radius) {
    return 'أنت خارج نطاق المكتب ($distance م، الحد المسموح $radius م). يمكنك تصفح السجل ولكن تسجيل الحضور والانصراف متوقف.';
  }

  @override
  String gpsPoorDisabledMsg(String accuracy, int maxAccuracy) {
    return 'دقة GPS الحالية ($accuracy م) أسوأ من الحد المطلوب ($maxAccuracy م). تحرك لمكان أوضح ثم أعد المحاولة.';
  }

  @override
  String get mockLocationDisabledMsg =>
      'تم اكتشاف موقع وهمي على الجهاز. تسجيل الحضور والانصراف معطل.';

  @override
  String get locationServiceDisabledMsg =>
      'خدمة تحديد الموقع (GPS) مغلقة. قم بتفعيلها للمتابعة.';

  @override
  String get locationPermissionDeniedMsg =>
      'إذن الموقع مطلوب للتحقق من وجودك داخل المكتب أثناء الحضور والانصراف.';

  @override
  String get openSettingsButton => 'فتح الإعدادات';

  @override
  String get grantLocationButton => 'السماح بالموقع';

  @override
  String get todayAttendanceTitle => 'حالة اليوم';

  @override
  String get notCheckedInYet => 'لم تسجل الحضور اليوم بعد';

  @override
  String get checkedInLabel => 'الحضور';

  @override
  String get checkedOutLabel => 'الانصراف';

  @override
  String get lateLabel => 'التأخير';

  @override
  String get workedLabel => 'ساعات العمل';

  @override
  String minutesShort(int mins) {
    return '$mins د';
  }

  @override
  String hoursMinutesFormat(int hours, int mins) {
    return '$hours س $mins د';
  }

  @override
  String holidayBanner(String name) {
    return 'عطلة رسمية: $name';
  }

  @override
  String get weekendBanner => 'اليوم إجازة نهاية أسبوع';

  @override
  String get manuallyEditedBadge => 'تم التعديل يدوياً';

  @override
  String get missingCheckOutBadge => 'انصراف مفقود';

  @override
  String get checkInSuccessMsg => 'تم تسجيل الحضور بنجاح';

  @override
  String get checkOutSuccessMsg => 'تم تسجيل الانصراف بنجاح';

  @override
  String get monthlySummaryTitle => 'الملخص الشهري';

  @override
  String get presentDaysLabel => 'أيام الحضور';

  @override
  String get absentDaysLabel => 'أيام الغياب';

  @override
  String get totalLateLabel => 'إجمالي التأخير';

  @override
  String get totalWorkedLabel => 'ساعات العمل';

  @override
  String get missingCheckOutDaysLabel => 'انصراف مفقود';

  @override
  String get attendanceHistoryTitle => 'سجل الحضور';

  @override
  String get filterDateRange => 'تصفية بالتاريخ';

  @override
  String get clearFilter => 'مسح التصفية';

  @override
  String get noRecordsFound => 'لا توجد سجلات حضور في هذه الفترة';

  @override
  String get loadMoreButton => 'تحميل المزيد';

  @override
  String get changeOwnPasswordTitle => 'تغيير كلمة المرور';

  @override
  String get passwordChangedSuccess => 'تم تحديث كلمة المرور بنجاح';

  @override
  String get accountInfoTitle => 'بيانات الحساب';

  @override
  String get jobTitleLabel => 'المسمى الوظيفي';

  @override
  String get workScheduleLabel => 'مواعيد العمل';

  @override
  String get adminNavDashboard => 'الرئيسية';

  @override
  String get adminNavEmployees => 'الموظفون';

  @override
  String get adminNavAttendance => 'الحضور';

  @override
  String get adminNavSettings => 'الإعدادات';

  @override
  String get presentTodayLabel => 'حاضرون اليوم';

  @override
  String get lateTodayLabel => 'متأخرون اليوم';

  @override
  String get absentTodayLabel => 'غائبون اليوم';

  @override
  String get checkedOutTodayLabel => 'انصرفوا اليوم';

  @override
  String get missingPrevCheckOutLabel => 'انصراف مفقود (أيام سابقة)';

  @override
  String activeEmployeesTotal(int count) {
    return 'إجمالي الموظفين النشطين: $count';
  }

  @override
  String get quickActionsTitle => 'التقارير والسجلات';

  @override
  String get monthlyReportsButton => 'التقارير الشهرية وتصدير Excel';

  @override
  String get auditLogsButton => 'سجل المراجعة (Audit Logs)';

  @override
  String get recoveryCodesButton => 'إصدار رموز استرداد المسؤول';

  @override
  String get recoveryCodesDialogTitle => 'رموز الاسترداد ذات الاستخدام الواحد';

  @override
  String get recoveryCodesWarning =>
      'احفظ هذه الرموز في مكان آمن الآن. لن تظهر مرة أخرى، ويمكن استخدام كل رمز مرة واحدة فقط عند فقدان هاتفك.';

  @override
  String get copyAllButton => 'نسخ الكل';

  @override
  String get copiedToClipboard => 'تم النسخ إلى الحافظة';

  @override
  String get searchEmployeesHint => 'بحث بالاسم أو البريد أو المسمى...';

  @override
  String get allFilter => 'الكل';

  @override
  String get activeOnly => 'النشطون';

  @override
  String get inactiveOnly => 'الموقوفون';

  @override
  String get createEmployeeTitle => 'إضافة موظف جديد';

  @override
  String get editEmployeeTitle => 'تعديل بيانات الموظف';

  @override
  String get fullNameLabel => 'الاسم الكامل';

  @override
  String get phoneLabel => 'رقم الهاتف';

  @override
  String get roleLabel => 'الدور';

  @override
  String get roleEmployee => 'موظف';

  @override
  String get roleAdmin => 'مسؤول';

  @override
  String get temporaryPasswordLabel => 'كلمة المرور المؤقتة';

  @override
  String get saveButton => 'حفظ';

  @override
  String get activeStatusLabel => 'الحساب نشط';

  @override
  String get deviceBoundLabel => 'جهاز مربوط';

  @override
  String get noDeviceBoundLabel => 'لا يوجد جهاز';

  @override
  String get mustChangePasswordBadge => 'تغيير كلمة المرور مطلوب';

  @override
  String get resetPasswordButton => 'إعادة تعيين كلمة المرور';

  @override
  String get resetDeviceButton => 'إلغاء ربط الجهاز';

  @override
  String get resetDeviceConfirm =>
      'سيتم إلغاء ربط الهاتف الحالي وإنهاء جميع جلسات الموظف فوراً. هل أنت متأكد؟';

  @override
  String get confirmButton => 'تأكيد';

  @override
  String get actionSuccessMsg => 'تم تنفيذ العملية بنجاح';

  @override
  String get officeLocationTitle => 'موقع الشركة على الخريطة';

  @override
  String get officeLocationHint =>
      'اضغط على الخريطة لتحديد موقع المكتب أو استخدم موقعك الحالي.';

  @override
  String get useCurrentLocationButton => 'تحديد موقعي الحالي';

  @override
  String get latitudeLabel => 'خط العرض (Latitude)';

  @override
  String get longitudeLabel => 'خط الطول (Longitude)';

  @override
  String get allowedRadiusLabel => 'نطاق الحضور المسموح (متر)';

  @override
  String get maxAccuracyLabel => 'أقصى خطأ GPS مقبول (متر)';

  @override
  String get companyNameLabel => 'اسم الشركة';

  @override
  String get workStartLabel => 'بداية العمل';

  @override
  String get workEndLabel => 'نهاية العمل';

  @override
  String get lateGraceLabel => 'فترة السماح (دقيقة)';

  @override
  String get weekendDaysLabel => 'أيام الإجازة الأسبوعية';

  @override
  String get timeZoneLabel => 'المنطقة الزمنية';

  @override
  String get saveSettingsButton => 'حفظ إعدادات الشركة';

  @override
  String get holidaysTitle => 'العطلات الرسمية';

  @override
  String get addHolidayButton => 'إضافة عطلة';

  @override
  String get holidayNameLabel => 'اسم العطلة';

  @override
  String get holidayDateLabel => 'تاريخ العطلة';

  @override
  String get filterByEmployee => 'تصفية بالموظف';

  @override
  String get allEmployees => 'جميع الموظفين';

  @override
  String get missingCheckOutOnly => 'انصراف مفقود فقط';

  @override
  String get attendanceDetailsTitle => 'تفاصيل سجل الحضور';

  @override
  String get checkInDistanceLabel => 'مسافة الحضور';

  @override
  String get checkOutDistanceLabel => 'مسافة الانصراف';

  @override
  String get manualCorrectionTitle => 'تعديل السجل يدوياً';

  @override
  String get manualEditReasonLabel => 'سبب التعديل (إلزامي)';

  @override
  String get manualEditReasonMin => 'يرجى إدخال سبب واضح لا يقل عن 5 أحرف';

  @override
  String get pickCheckInTime => 'تحديد وقت الحضور';

  @override
  String get pickCheckOutTime => 'تحديد وقت الانصراف';

  @override
  String get exportExcelButton => 'تصدير Excel';

  @override
  String get auditActionLabel => 'الإجراء';

  @override
  String get auditEntityLabel => 'الكيان';
}

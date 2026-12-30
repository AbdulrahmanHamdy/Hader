import 'dart:async';

import 'package:flutter/foundation.dart';
import 'package:flutter/widgets.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:intl/intl.dart' as intl;

import 'app_localizations_ar.dart';
import 'app_localizations_en.dart';

// ignore_for_file: type=lint

/// Callers can lookup localized strings with an instance of AppLocalizations
/// returned by `AppLocalizations.of(context)`.
///
/// Applications need to include `AppLocalizations.delegate()` in their app's
/// `localizationDelegates` list, and the locales they support in the app's
/// `supportedLocales` list. For example:
///
/// ```dart
/// import 'l10n/app_localizations.dart';
///
/// return MaterialApp(
///   localizationsDelegates: AppLocalizations.localizationsDelegates,
///   supportedLocales: AppLocalizations.supportedLocales,
///   home: MyApplicationHome(),
/// );
/// ```
///
/// ## Update pubspec.yaml
///
/// Please make sure to update your pubspec.yaml to include the following
/// packages:
///
/// ```yaml
/// dependencies:
///   # Internationalization support.
///   flutter_localizations:
///     sdk: flutter
///   intl: any # Use the pinned version from flutter_localizations
///
///   # Rest of dependencies
/// ```
///
/// ## iOS Applications
///
/// iOS applications define key application metadata, including supported
/// locales, in an Info.plist file that is built into the application bundle.
/// To configure the locales supported by your app, you’ll need to edit this
/// file.
///
/// First, open your project’s ios/Runner.xcworkspace Xcode workspace file.
/// Then, in the Project Navigator, open the Info.plist file under the Runner
/// project’s Runner folder.
///
/// Next, select the Information Property List item, select Add Item from the
/// Editor menu, then select Localizations from the pop-up menu.
///
/// Select and expand the newly-created Localizations item then, for each
/// locale your application supports, add a new item and select the locale
/// you wish to add from the pop-up menu in the Value field. This list should
/// be consistent with the languages listed in the AppLocalizations.supportedLocales
/// property.
abstract class AppLocalizations {
  AppLocalizations(String locale)
    : localeName = intl.Intl.canonicalizedLocale(locale.toString());

  final String localeName;

  static AppLocalizations of(BuildContext context) {
    return Localizations.of<AppLocalizations>(context, AppLocalizations)!;
  }

  static const LocalizationsDelegate<AppLocalizations> delegate =
      _AppLocalizationsDelegate();

  /// A list of this localizations delegate along with the default localizations
  /// delegates.
  ///
  /// Returns a list of localizations delegates containing this delegate along with
  /// GlobalMaterialLocalizations.delegates.
  ///
  /// Additional delegates can be added by appending to this list in
  /// MaterialApp. This list does not have to be used at all if a custom list
  /// of delegates is preferred or required.
  static const List<LocalizationsDelegate<dynamic>> localizationsDelegates =
      <LocalizationsDelegate<dynamic>>[
        delegate,
        ...GlobalMaterialLocalizations.delegates,
      ];

  /// A list of this localizations delegate's supported locales.
  static const List<Locale> supportedLocales = <Locale>[
    Locale('ar'),
    Locale('en'),
  ];

  /// No description provided for @appTitle.
  ///
  /// In ar, this message translates to:
  /// **'حاضر'**
  String get appTitle;

  /// No description provided for @appSubtitle.
  ///
  /// In ar, this message translates to:
  /// **'نظام حضور وانصراف الشركة'**
  String get appSubtitle;

  /// No description provided for @languageArabic.
  ///
  /// In ar, this message translates to:
  /// **'العربية'**
  String get languageArabic;

  /// No description provided for @languageEnglish.
  ///
  /// In ar, this message translates to:
  /// **'English'**
  String get languageEnglish;

  /// No description provided for @themeSystem.
  ///
  /// In ar, this message translates to:
  /// **'تلقائي'**
  String get themeSystem;

  /// No description provided for @themeLight.
  ///
  /// In ar, this message translates to:
  /// **'فاتح'**
  String get themeLight;

  /// No description provided for @themeDark.
  ///
  /// In ar, this message translates to:
  /// **'داكن'**
  String get themeDark;

  /// No description provided for @loginTitle.
  ///
  /// In ar, this message translates to:
  /// **'تسجيل الدخول'**
  String get loginTitle;

  /// No description provided for @loginSubtitle.
  ///
  /// In ar, this message translates to:
  /// **'أدخل بريدك الإلكتروني وكلمة المرور للمتابعة'**
  String get loginSubtitle;

  /// No description provided for @emailLabel.
  ///
  /// In ar, this message translates to:
  /// **'البريد الإلكتروني'**
  String get emailLabel;

  /// No description provided for @passwordLabel.
  ///
  /// In ar, this message translates to:
  /// **'كلمة المرور'**
  String get passwordLabel;

  /// No description provided for @signInButton.
  ///
  /// In ar, this message translates to:
  /// **'تسجيل الدخول'**
  String get signInButton;

  /// No description provided for @biometricSignInButton.
  ///
  /// In ar, this message translates to:
  /// **'الدخول بالبصمة'**
  String get biometricSignInButton;

  /// No description provided for @biometricQuickHint.
  ///
  /// In ar, this message translates to:
  /// **'هذا الجهاز مربوط بحساب {email}'**
  String biometricQuickHint(String email);

  /// No description provided for @useAnotherAccount.
  ///
  /// In ar, this message translates to:
  /// **'استخدام حساب آخر'**
  String get useAnotherAccount;

  /// No description provided for @adminRecoveryLink.
  ///
  /// In ar, this message translates to:
  /// **'فقدت الهاتف؟ استرداد حساب المسؤول'**
  String get adminRecoveryLink;

  /// No description provided for @recoveryTitle.
  ///
  /// In ar, this message translates to:
  /// **'استرداد حساب المسؤول'**
  String get recoveryTitle;

  /// No description provided for @recoverySubtitle.
  ///
  /// In ar, this message translates to:
  /// **'أدخل بيانات المسؤول وأحد رموز الاسترداد ذات الاستخدام الواحد لإلغاء ربط الهاتف المفقود.'**
  String get recoverySubtitle;

  /// No description provided for @recoveryCodeLabel.
  ///
  /// In ar, this message translates to:
  /// **'رمز الاسترداد'**
  String get recoveryCodeLabel;

  /// No description provided for @recoverySubmitButton.
  ///
  /// In ar, this message translates to:
  /// **'استرداد وربط جهاز جديد'**
  String get recoverySubmitButton;

  /// No description provided for @changePasswordTitle.
  ///
  /// In ar, this message translates to:
  /// **'تغيير كلمة المرور'**
  String get changePasswordTitle;

  /// No description provided for @changePasswordForcedSubtitle.
  ///
  /// In ar, this message translates to:
  /// **'لأمانك، يجب تغيير كلمة المرور المؤقتة قبل متابعة التسجيل.'**
  String get changePasswordForcedSubtitle;

  /// No description provided for @currentPasswordLabel.
  ///
  /// In ar, this message translates to:
  /// **'كلمة المرور الحالية'**
  String get currentPasswordLabel;

  /// No description provided for @newPasswordLabel.
  ///
  /// In ar, this message translates to:
  /// **'كلمة المرور الجديدة'**
  String get newPasswordLabel;

  /// No description provided for @confirmPasswordLabel.
  ///
  /// In ar, this message translates to:
  /// **'تأكيد كلمة المرور الجديدة'**
  String get confirmPasswordLabel;

  /// No description provided for @passwordRulesHint.
  ///
  /// In ar, this message translates to:
  /// **'8 أحرف على الأقل، تشمل حرفاً كبيراً وصغيراً ورقماً ورمزاً خاصاً.'**
  String get passwordRulesHint;

  /// No description provided for @savePasswordButton.
  ///
  /// In ar, this message translates to:
  /// **'حفظ كلمة المرور'**
  String get savePasswordButton;

  /// No description provided for @registerDeviceTitle.
  ///
  /// In ar, this message translates to:
  /// **'ربط هذا الجهاز'**
  String get registerDeviceTitle;

  /// No description provided for @registerDeviceSubtitle.
  ///
  /// In ar, this message translates to:
  /// **'يتم إنشاء مفتاح تشفير داخل شريحة الأمان بالهاتف ومربوط ببصمتك. لا تغادر بيانات البصمة هاتفك مطلقاً.'**
  String get registerDeviceSubtitle;

  /// No description provided for @registerDeviceButton.
  ///
  /// In ar, this message translates to:
  /// **'إنشاء المفتاح والتحقق بالبصمة'**
  String get registerDeviceButton;

  /// No description provided for @biometricPromptTitle.
  ///
  /// In ar, this message translates to:
  /// **'التحقق بالبصمة'**
  String get biometricPromptTitle;

  /// No description provided for @biometricPromptLogin.
  ///
  /// In ar, this message translates to:
  /// **'أكد هويتك لتسجيل الدخول إلى حاضر'**
  String get biometricPromptLogin;

  /// No description provided for @biometricPromptRegister.
  ///
  /// In ar, this message translates to:
  /// **'أكد هويتك لتفعيل ربط هذا الجهاز'**
  String get biometricPromptRegister;

  /// No description provided for @biometricPromptCheckIn.
  ///
  /// In ar, this message translates to:
  /// **'أكد هويتك لتسجيل الحضور'**
  String get biometricPromptCheckIn;

  /// No description provided for @biometricPromptCheckOut.
  ///
  /// In ar, this message translates to:
  /// **'أكد هويتك لتسجيل الانصراف'**
  String get biometricPromptCheckOut;

  /// No description provided for @cancelLabel.
  ///
  /// In ar, this message translates to:
  /// **'إلغاء'**
  String get cancelLabel;

  /// No description provided for @biometricBlockedTitle.
  ///
  /// In ar, this message translates to:
  /// **'البصمة مطلوبة'**
  String get biometricBlockedTitle;

  /// No description provided for @biometricNoHardware.
  ///
  /// In ar, this message translates to:
  /// **'هذا الهاتف لا يدعم المصادقة البيومترية القوية المطلوبة لاستخدام حاضر.'**
  String get biometricNoHardware;

  /// No description provided for @biometricNoneEnrolled.
  ///
  /// In ar, this message translates to:
  /// **'يرجى تفعيل بصمة الإصبع أو الوجه في إعدادات الهاتف أولاً للمتابعة.'**
  String get biometricNoneEnrolled;

  /// No description provided for @biometricUnavailable.
  ///
  /// In ar, this message translates to:
  /// **'المصادقة البيومترية غير متاحة حالياً على هذا الجهاز.'**
  String get biometricUnavailable;

  /// No description provided for @biometricKeyInvalidated.
  ///
  /// In ar, this message translates to:
  /// **'تم تغيير البصمات المسجلة على الهاتف مما أدى لإلغاء مفتاح الأمان. يرجى التواصل مع المسؤول لإعادة ضبط جهازك.'**
  String get biometricKeyInvalidated;

  /// No description provided for @biometricCancelled.
  ///
  /// In ar, this message translates to:
  /// **'تم إلغاء التحقق بالبصمة.'**
  String get biometricCancelled;

  /// No description provided for @biometricLockout.
  ///
  /// In ar, this message translates to:
  /// **'تم قفل البصمة مؤقتاً لكثرة المحاولات. حاول لاحقاً.'**
  String get biometricLockout;

  /// No description provided for @retryCheck.
  ///
  /// In ar, this message translates to:
  /// **'إعادة الفحص'**
  String get retryCheck;

  /// No description provided for @logoutButton.
  ///
  /// In ar, this message translates to:
  /// **'تسجيل الخروج'**
  String get logoutButton;

  /// No description provided for @employeeHomeTitle.
  ///
  /// In ar, this message translates to:
  /// **'بوابة الموظف'**
  String get employeeHomeTitle;

  /// No description provided for @adminHomeTitle.
  ///
  /// In ar, this message translates to:
  /// **'لوحة تحكم المسؤول'**
  String get adminHomeTitle;

  /// No description provided for @welcomeUser.
  ///
  /// In ar, this message translates to:
  /// **'مرحباً، {name}'**
  String welcomeUser(String name);

  /// No description provided for @phasePlaceholderNotice.
  ///
  /// In ar, this message translates to:
  /// **'تم تسجيل الدخول وربط الجهاز بنجاح. سيتم استكمال شاشات هذه البوابة في المرحلة القادمة.'**
  String get phasePlaceholderNotice;

  /// No description provided for @validationRequired.
  ///
  /// In ar, this message translates to:
  /// **'هذا الحقل مطلوب'**
  String get validationRequired;

  /// No description provided for @validationInvalidEmail.
  ///
  /// In ar, this message translates to:
  /// **'يرجى إدخال بريد إلكتروني صحيح'**
  String get validationInvalidEmail;

  /// No description provided for @validationPasswordMismatch.
  ///
  /// In ar, this message translates to:
  /// **'كلمتا المرور غير متطابقتين'**
  String get validationPasswordMismatch;

  /// No description provided for @validationWeakPassword.
  ///
  /// In ar, this message translates to:
  /// **'كلمة المرور لا تستوفي شروط الأمان'**
  String get validationWeakPassword;

  /// No description provided for @errNoInternet.
  ///
  /// In ar, this message translates to:
  /// **'لا يوجد اتصال بالإنترنت. يرجى التحقق من الشبكة.'**
  String get errNoInternet;

  /// No description provided for @errInvalidCredentials.
  ///
  /// In ar, this message translates to:
  /// **'البريد الإلكتروني أو كلمة المرور غير صحيحة.'**
  String get errInvalidCredentials;

  /// No description provided for @errAccountInactive.
  ///
  /// In ar, this message translates to:
  /// **'تم إيقاف هذا الحساب. تواصل مع المسؤول.'**
  String get errAccountInactive;

  /// No description provided for @errAccountLocked.
  ///
  /// In ar, this message translates to:
  /// **'تم قفل الحساب مؤقتاً لكثرة المحاولات الفاشلة.'**
  String get errAccountLocked;

  /// No description provided for @errDeviceNotRegistered.
  ///
  /// In ar, this message translates to:
  /// **'لا يوجد جهاز مفعل مربوط بهذا الحساب.'**
  String get errDeviceNotRegistered;

  /// No description provided for @errDeviceRevoked.
  ///
  /// In ar, this message translates to:
  /// **'تم إلغاء ربط هذا الجهاز من قبل المسؤول.'**
  String get errDeviceRevoked;

  /// No description provided for @errDeviceAlreadyRegistered.
  ///
  /// In ar, this message translates to:
  /// **'يوجد جهاز آخر مربوط بالفعل. اطلب من المسؤول إعادة الضبط.'**
  String get errDeviceAlreadyRegistered;

  /// No description provided for @errChallengeExpired.
  ///
  /// In ar, this message translates to:
  /// **'انتهت صلاحية التحدي الأمني. حاول مرة أخرى.'**
  String get errChallengeExpired;

  /// No description provided for @errChallengeUsed.
  ///
  /// In ar, this message translates to:
  /// **'تم استخدام هذا التحدي بالفعل.'**
  String get errChallengeUsed;

  /// No description provided for @errInvalidSignature.
  ///
  /// In ar, this message translates to:
  /// **'فشل التحقق من التوقيع البيومتري.'**
  String get errInvalidSignature;

  /// No description provided for @errTokenReuse.
  ///
  /// In ar, this message translates to:
  /// **'تم رصد استخدام غير مصرح به للجلسة. يرجى تسجيل الدخول مجدداً.'**
  String get errTokenReuse;

  /// No description provided for @errInvalidRecoveryCode.
  ///
  /// In ar, this message translates to:
  /// **'رمز الاسترداد غير صحيح أو مستخدم من قبل.'**
  String get errInvalidRecoveryCode;

  /// No description provided for @errRecoveryNotAllowed.
  ///
  /// In ar, this message translates to:
  /// **'رموز الاسترداد متاحة لحسابات المسؤولين فقط.'**
  String get errRecoveryNotAllowed;

  /// No description provided for @errRateLimited.
  ///
  /// In ar, this message translates to:
  /// **'محاولات كثيرة جداً. يرجى الانتظار دقيقة.'**
  String get errRateLimited;

  /// No description provided for @errOutsideGeofence.
  ///
  /// In ar, this message translates to:
  /// **'أنت خارج نطاق موقع الشركة المسموح به.'**
  String get errOutsideGeofence;

  /// No description provided for @errMockLocation.
  ///
  /// In ar, this message translates to:
  /// **'تم اكتشاف موقع وهمي. يرجى إيقاف تطبيقات تزييف الموقع.'**
  String get errMockLocation;

  /// No description provided for @errGpsAccuracy.
  ///
  /// In ar, this message translates to:
  /// **'دقة GPS غير كافية حالياً. تحرك لمكان مكشوف وحاول مجدداً.'**
  String get errGpsAccuracy;

  /// No description provided for @errUnknown.
  ///
  /// In ar, this message translates to:
  /// **'حدث خطأ غير متوقع. حاول مرة أخرى.'**
  String get errUnknown;

  /// No description provided for @navToday.
  ///
  /// In ar, this message translates to:
  /// **'اليوم'**
  String get navToday;

  /// No description provided for @navHistory.
  ///
  /// In ar, this message translates to:
  /// **'السجل'**
  String get navHistory;

  /// No description provided for @navAccount.
  ///
  /// In ar, this message translates to:
  /// **'الحساب'**
  String get navAccount;

  /// No description provided for @checkInButton.
  ///
  /// In ar, this message translates to:
  /// **'تسجيل حضور'**
  String get checkInButton;

  /// No description provided for @checkOutButton.
  ///
  /// In ar, this message translates to:
  /// **'تسجيل انصراف'**
  String get checkOutButton;

  /// No description provided for @refreshLocationButton.
  ///
  /// In ar, this message translates to:
  /// **'تحديث الموقع والحالة'**
  String get refreshLocationButton;

  /// No description provided for @insideOfficeStatus.
  ///
  /// In ar, this message translates to:
  /// **'داخل نطاق المكتب ({distance} م / المسموح {radius} م)'**
  String insideOfficeStatus(String distance, int radius);

  /// No description provided for @outsideOfficeDisabledMsg.
  ///
  /// In ar, this message translates to:
  /// **'أنت خارج نطاق المكتب ({distance} م، الحد المسموح {radius} م). يمكنك تصفح السجل ولكن تسجيل الحضور والانصراف متوقف.'**
  String outsideOfficeDisabledMsg(String distance, int radius);

  /// No description provided for @gpsPoorDisabledMsg.
  ///
  /// In ar, this message translates to:
  /// **'دقة GPS الحالية ({accuracy} م) أسوأ من الحد المطلوب ({maxAccuracy} م). تحرك لمكان أوضح ثم أعد المحاولة.'**
  String gpsPoorDisabledMsg(String accuracy, int maxAccuracy);

  /// No description provided for @mockLocationDisabledMsg.
  ///
  /// In ar, this message translates to:
  /// **'تم اكتشاف موقع وهمي على الجهاز. تسجيل الحضور والانصراف معطل.'**
  String get mockLocationDisabledMsg;

  /// No description provided for @locationServiceDisabledMsg.
  ///
  /// In ar, this message translates to:
  /// **'خدمة تحديد الموقع (GPS) مغلقة. قم بتفعيلها للمتابعة.'**
  String get locationServiceDisabledMsg;

  /// No description provided for @locationPermissionDeniedMsg.
  ///
  /// In ar, this message translates to:
  /// **'إذن الموقع مطلوب للتحقق من وجودك داخل المكتب أثناء الحضور والانصراف.'**
  String get locationPermissionDeniedMsg;

  /// No description provided for @openSettingsButton.
  ///
  /// In ar, this message translates to:
  /// **'فتح الإعدادات'**
  String get openSettingsButton;

  /// No description provided for @grantLocationButton.
  ///
  /// In ar, this message translates to:
  /// **'السماح بالموقع'**
  String get grantLocationButton;

  /// No description provided for @todayAttendanceTitle.
  ///
  /// In ar, this message translates to:
  /// **'حالة اليوم'**
  String get todayAttendanceTitle;

  /// No description provided for @notCheckedInYet.
  ///
  /// In ar, this message translates to:
  /// **'لم تسجل الحضور اليوم بعد'**
  String get notCheckedInYet;

  /// No description provided for @checkedInLabel.
  ///
  /// In ar, this message translates to:
  /// **'الحضور'**
  String get checkedInLabel;

  /// No description provided for @checkedOutLabel.
  ///
  /// In ar, this message translates to:
  /// **'الانصراف'**
  String get checkedOutLabel;

  /// No description provided for @lateLabel.
  ///
  /// In ar, this message translates to:
  /// **'التأخير'**
  String get lateLabel;

  /// No description provided for @workedLabel.
  ///
  /// In ar, this message translates to:
  /// **'ساعات العمل'**
  String get workedLabel;

  /// No description provided for @minutesShort.
  ///
  /// In ar, this message translates to:
  /// **'{mins} د'**
  String minutesShort(int mins);

  /// No description provided for @hoursMinutesFormat.
  ///
  /// In ar, this message translates to:
  /// **'{hours} س {mins} د'**
  String hoursMinutesFormat(int hours, int mins);

  /// No description provided for @holidayBanner.
  ///
  /// In ar, this message translates to:
  /// **'عطلة رسمية: {name}'**
  String holidayBanner(String name);

  /// No description provided for @weekendBanner.
  ///
  /// In ar, this message translates to:
  /// **'اليوم إجازة نهاية أسبوع'**
  String get weekendBanner;

  /// No description provided for @manuallyEditedBadge.
  ///
  /// In ar, this message translates to:
  /// **'تم التعديل يدوياً'**
  String get manuallyEditedBadge;

  /// No description provided for @missingCheckOutBadge.
  ///
  /// In ar, this message translates to:
  /// **'انصراف مفقود'**
  String get missingCheckOutBadge;

  /// No description provided for @checkInSuccessMsg.
  ///
  /// In ar, this message translates to:
  /// **'تم تسجيل الحضور بنجاح'**
  String get checkInSuccessMsg;

  /// No description provided for @checkOutSuccessMsg.
  ///
  /// In ar, this message translates to:
  /// **'تم تسجيل الانصراف بنجاح'**
  String get checkOutSuccessMsg;

  /// No description provided for @monthlySummaryTitle.
  ///
  /// In ar, this message translates to:
  /// **'الملخص الشهري'**
  String get monthlySummaryTitle;

  /// No description provided for @presentDaysLabel.
  ///
  /// In ar, this message translates to:
  /// **'أيام الحضور'**
  String get presentDaysLabel;

  /// No description provided for @absentDaysLabel.
  ///
  /// In ar, this message translates to:
  /// **'أيام الغياب'**
  String get absentDaysLabel;

  /// No description provided for @totalLateLabel.
  ///
  /// In ar, this message translates to:
  /// **'إجمالي التأخير'**
  String get totalLateLabel;

  /// No description provided for @totalWorkedLabel.
  ///
  /// In ar, this message translates to:
  /// **'ساعات العمل'**
  String get totalWorkedLabel;

  /// No description provided for @missingCheckOutDaysLabel.
  ///
  /// In ar, this message translates to:
  /// **'انصراف مفقود'**
  String get missingCheckOutDaysLabel;

  /// No description provided for @attendanceHistoryTitle.
  ///
  /// In ar, this message translates to:
  /// **'سجل الحضور'**
  String get attendanceHistoryTitle;

  /// No description provided for @filterDateRange.
  ///
  /// In ar, this message translates to:
  /// **'تصفية بالتاريخ'**
  String get filterDateRange;

  /// No description provided for @clearFilter.
  ///
  /// In ar, this message translates to:
  /// **'مسح التصفية'**
  String get clearFilter;

  /// No description provided for @noRecordsFound.
  ///
  /// In ar, this message translates to:
  /// **'لا توجد سجلات حضور في هذه الفترة'**
  String get noRecordsFound;

  /// No description provided for @loadMoreButton.
  ///
  /// In ar, this message translates to:
  /// **'تحميل المزيد'**
  String get loadMoreButton;

  /// No description provided for @changeOwnPasswordTitle.
  ///
  /// In ar, this message translates to:
  /// **'تغيير كلمة المرور'**
  String get changeOwnPasswordTitle;

  /// No description provided for @passwordChangedSuccess.
  ///
  /// In ar, this message translates to:
  /// **'تم تحديث كلمة المرور بنجاح'**
  String get passwordChangedSuccess;

  /// No description provided for @accountInfoTitle.
  ///
  /// In ar, this message translates to:
  /// **'بيانات الحساب'**
  String get accountInfoTitle;

  /// No description provided for @jobTitleLabel.
  ///
  /// In ar, this message translates to:
  /// **'المسمى الوظيفي'**
  String get jobTitleLabel;

  /// No description provided for @workScheduleLabel.
  ///
  /// In ar, this message translates to:
  /// **'مواعيد العمل'**
  String get workScheduleLabel;

  /// No description provided for @adminNavDashboard.
  ///
  /// In ar, this message translates to:
  /// **'الرئيسية'**
  String get adminNavDashboard;

  /// No description provided for @adminNavEmployees.
  ///
  /// In ar, this message translates to:
  /// **'الموظفون'**
  String get adminNavEmployees;

  /// No description provided for @adminNavAttendance.
  ///
  /// In ar, this message translates to:
  /// **'الحضور'**
  String get adminNavAttendance;

  /// No description provided for @adminNavSettings.
  ///
  /// In ar, this message translates to:
  /// **'الإعدادات'**
  String get adminNavSettings;

  /// No description provided for @presentTodayLabel.
  ///
  /// In ar, this message translates to:
  /// **'حاضرون اليوم'**
  String get presentTodayLabel;

  /// No description provided for @lateTodayLabel.
  ///
  /// In ar, this message translates to:
  /// **'متأخرون اليوم'**
  String get lateTodayLabel;

  /// No description provided for @absentTodayLabel.
  ///
  /// In ar, this message translates to:
  /// **'غائبون اليوم'**
  String get absentTodayLabel;

  /// No description provided for @checkedOutTodayLabel.
  ///
  /// In ar, this message translates to:
  /// **'انصرفوا اليوم'**
  String get checkedOutTodayLabel;

  /// No description provided for @missingPrevCheckOutLabel.
  ///
  /// In ar, this message translates to:
  /// **'انصراف مفقود (أيام سابقة)'**
  String get missingPrevCheckOutLabel;

  /// No description provided for @activeEmployeesTotal.
  ///
  /// In ar, this message translates to:
  /// **'إجمالي الموظفين النشطين: {count}'**
  String activeEmployeesTotal(int count);

  /// No description provided for @quickActionsTitle.
  ///
  /// In ar, this message translates to:
  /// **'التقارير والسجلات'**
  String get quickActionsTitle;

  /// No description provided for @monthlyReportsButton.
  ///
  /// In ar, this message translates to:
  /// **'التقارير الشهرية وتصدير Excel'**
  String get monthlyReportsButton;

  /// No description provided for @auditLogsButton.
  ///
  /// In ar, this message translates to:
  /// **'سجل المراجعة (Audit Logs)'**
  String get auditLogsButton;

  /// No description provided for @recoveryCodesButton.
  ///
  /// In ar, this message translates to:
  /// **'إصدار رموز استرداد المسؤول'**
  String get recoveryCodesButton;

  /// No description provided for @recoveryCodesDialogTitle.
  ///
  /// In ar, this message translates to:
  /// **'رموز الاسترداد ذات الاستخدام الواحد'**
  String get recoveryCodesDialogTitle;

  /// No description provided for @recoveryCodesWarning.
  ///
  /// In ar, this message translates to:
  /// **'احفظ هذه الرموز في مكان آمن الآن. لن تظهر مرة أخرى، ويمكن استخدام كل رمز مرة واحدة فقط عند فقدان هاتفك.'**
  String get recoveryCodesWarning;

  /// No description provided for @copyAllButton.
  ///
  /// In ar, this message translates to:
  /// **'نسخ الكل'**
  String get copyAllButton;

  /// No description provided for @copiedToClipboard.
  ///
  /// In ar, this message translates to:
  /// **'تم النسخ إلى الحافظة'**
  String get copiedToClipboard;

  /// No description provided for @searchEmployeesHint.
  ///
  /// In ar, this message translates to:
  /// **'بحث بالاسم أو البريد أو المسمى...'**
  String get searchEmployeesHint;

  /// No description provided for @allFilter.
  ///
  /// In ar, this message translates to:
  /// **'الكل'**
  String get allFilter;

  /// No description provided for @activeOnly.
  ///
  /// In ar, this message translates to:
  /// **'النشطون'**
  String get activeOnly;

  /// No description provided for @inactiveOnly.
  ///
  /// In ar, this message translates to:
  /// **'الموقوفون'**
  String get inactiveOnly;

  /// No description provided for @createEmployeeTitle.
  ///
  /// In ar, this message translates to:
  /// **'إضافة موظف جديد'**
  String get createEmployeeTitle;

  /// No description provided for @editEmployeeTitle.
  ///
  /// In ar, this message translates to:
  /// **'تعديل بيانات الموظف'**
  String get editEmployeeTitle;

  /// No description provided for @fullNameLabel.
  ///
  /// In ar, this message translates to:
  /// **'الاسم الكامل'**
  String get fullNameLabel;

  /// No description provided for @phoneLabel.
  ///
  /// In ar, this message translates to:
  /// **'رقم الهاتف'**
  String get phoneLabel;

  /// No description provided for @roleLabel.
  ///
  /// In ar, this message translates to:
  /// **'الدور'**
  String get roleLabel;

  /// No description provided for @roleEmployee.
  ///
  /// In ar, this message translates to:
  /// **'موظف'**
  String get roleEmployee;

  /// No description provided for @roleAdmin.
  ///
  /// In ar, this message translates to:
  /// **'مسؤول'**
  String get roleAdmin;

  /// No description provided for @temporaryPasswordLabel.
  ///
  /// In ar, this message translates to:
  /// **'كلمة المرور المؤقتة'**
  String get temporaryPasswordLabel;

  /// No description provided for @saveButton.
  ///
  /// In ar, this message translates to:
  /// **'حفظ'**
  String get saveButton;

  /// No description provided for @activeStatusLabel.
  ///
  /// In ar, this message translates to:
  /// **'الحساب نشط'**
  String get activeStatusLabel;

  /// No description provided for @deviceBoundLabel.
  ///
  /// In ar, this message translates to:
  /// **'جهاز مربوط'**
  String get deviceBoundLabel;

  /// No description provided for @noDeviceBoundLabel.
  ///
  /// In ar, this message translates to:
  /// **'لا يوجد جهاز'**
  String get noDeviceBoundLabel;

  /// No description provided for @mustChangePasswordBadge.
  ///
  /// In ar, this message translates to:
  /// **'تغيير كلمة المرور مطلوب'**
  String get mustChangePasswordBadge;

  /// No description provided for @resetPasswordButton.
  ///
  /// In ar, this message translates to:
  /// **'إعادة تعيين كلمة المرور'**
  String get resetPasswordButton;

  /// No description provided for @resetDeviceButton.
  ///
  /// In ar, this message translates to:
  /// **'إلغاء ربط الجهاز'**
  String get resetDeviceButton;

  /// No description provided for @resetDeviceConfirm.
  ///
  /// In ar, this message translates to:
  /// **'سيتم إلغاء ربط الهاتف الحالي وإنهاء جميع جلسات الموظف فوراً. هل أنت متأكد؟'**
  String get resetDeviceConfirm;

  /// No description provided for @confirmButton.
  ///
  /// In ar, this message translates to:
  /// **'تأكيد'**
  String get confirmButton;

  /// No description provided for @actionSuccessMsg.
  ///
  /// In ar, this message translates to:
  /// **'تم تنفيذ العملية بنجاح'**
  String get actionSuccessMsg;

  /// No description provided for @officeLocationTitle.
  ///
  /// In ar, this message translates to:
  /// **'موقع الشركة على الخريطة'**
  String get officeLocationTitle;

  /// No description provided for @officeLocationHint.
  ///
  /// In ar, this message translates to:
  /// **'اضغط على الخريطة لتحديد موقع المكتب أو استخدم موقعك الحالي.'**
  String get officeLocationHint;

  /// No description provided for @useCurrentLocationButton.
  ///
  /// In ar, this message translates to:
  /// **'تحديد موقعي الحالي'**
  String get useCurrentLocationButton;

  /// No description provided for @latitudeLabel.
  ///
  /// In ar, this message translates to:
  /// **'خط العرض (Latitude)'**
  String get latitudeLabel;

  /// No description provided for @longitudeLabel.
  ///
  /// In ar, this message translates to:
  /// **'خط الطول (Longitude)'**
  String get longitudeLabel;

  /// No description provided for @allowedRadiusLabel.
  ///
  /// In ar, this message translates to:
  /// **'نطاق الحضور المسموح (متر)'**
  String get allowedRadiusLabel;

  /// No description provided for @maxAccuracyLabel.
  ///
  /// In ar, this message translates to:
  /// **'أقصى خطأ GPS مقبول (متر)'**
  String get maxAccuracyLabel;

  /// No description provided for @companyNameLabel.
  ///
  /// In ar, this message translates to:
  /// **'اسم الشركة'**
  String get companyNameLabel;

  /// No description provided for @workStartLabel.
  ///
  /// In ar, this message translates to:
  /// **'بداية العمل'**
  String get workStartLabel;

  /// No description provided for @workEndLabel.
  ///
  /// In ar, this message translates to:
  /// **'نهاية العمل'**
  String get workEndLabel;

  /// No description provided for @lateGraceLabel.
  ///
  /// In ar, this message translates to:
  /// **'فترة السماح (دقيقة)'**
  String get lateGraceLabel;

  /// No description provided for @weekendDaysLabel.
  ///
  /// In ar, this message translates to:
  /// **'أيام الإجازة الأسبوعية'**
  String get weekendDaysLabel;

  /// No description provided for @timeZoneLabel.
  ///
  /// In ar, this message translates to:
  /// **'المنطقة الزمنية'**
  String get timeZoneLabel;

  /// No description provided for @saveSettingsButton.
  ///
  /// In ar, this message translates to:
  /// **'حفظ إعدادات الشركة'**
  String get saveSettingsButton;

  /// No description provided for @holidaysTitle.
  ///
  /// In ar, this message translates to:
  /// **'العطلات الرسمية'**
  String get holidaysTitle;

  /// No description provided for @addHolidayButton.
  ///
  /// In ar, this message translates to:
  /// **'إضافة عطلة'**
  String get addHolidayButton;

  /// No description provided for @holidayNameLabel.
  ///
  /// In ar, this message translates to:
  /// **'اسم العطلة'**
  String get holidayNameLabel;

  /// No description provided for @holidayDateLabel.
  ///
  /// In ar, this message translates to:
  /// **'تاريخ العطلة'**
  String get holidayDateLabel;

  /// No description provided for @filterByEmployee.
  ///
  /// In ar, this message translates to:
  /// **'تصفية بالموظف'**
  String get filterByEmployee;

  /// No description provided for @allEmployees.
  ///
  /// In ar, this message translates to:
  /// **'جميع الموظفين'**
  String get allEmployees;

  /// No description provided for @missingCheckOutOnly.
  ///
  /// In ar, this message translates to:
  /// **'انصراف مفقود فقط'**
  String get missingCheckOutOnly;

  /// No description provided for @attendanceDetailsTitle.
  ///
  /// In ar, this message translates to:
  /// **'تفاصيل سجل الحضور'**
  String get attendanceDetailsTitle;

  /// No description provided for @checkInDistanceLabel.
  ///
  /// In ar, this message translates to:
  /// **'مسافة الحضور'**
  String get checkInDistanceLabel;

  /// No description provided for @checkOutDistanceLabel.
  ///
  /// In ar, this message translates to:
  /// **'مسافة الانصراف'**
  String get checkOutDistanceLabel;

  /// No description provided for @manualCorrectionTitle.
  ///
  /// In ar, this message translates to:
  /// **'تعديل السجل يدوياً'**
  String get manualCorrectionTitle;

  /// No description provided for @manualEditReasonLabel.
  ///
  /// In ar, this message translates to:
  /// **'سبب التعديل (إلزامي)'**
  String get manualEditReasonLabel;

  /// No description provided for @manualEditReasonMin.
  ///
  /// In ar, this message translates to:
  /// **'يرجى إدخال سبب واضح لا يقل عن 5 أحرف'**
  String get manualEditReasonMin;

  /// No description provided for @pickCheckInTime.
  ///
  /// In ar, this message translates to:
  /// **'تحديد وقت الحضور'**
  String get pickCheckInTime;

  /// No description provided for @pickCheckOutTime.
  ///
  /// In ar, this message translates to:
  /// **'تحديد وقت الانصراف'**
  String get pickCheckOutTime;

  /// No description provided for @exportExcelButton.
  ///
  /// In ar, this message translates to:
  /// **'تصدير Excel'**
  String get exportExcelButton;

  /// No description provided for @auditActionLabel.
  ///
  /// In ar, this message translates to:
  /// **'الإجراء'**
  String get auditActionLabel;

  /// No description provided for @auditEntityLabel.
  ///
  /// In ar, this message translates to:
  /// **'الكيان'**
  String get auditEntityLabel;

  /// No description provided for @errOverlappingLeave.
  ///
  /// In ar, this message translates to:
  /// **'يتعارض هذا الطلب مع إجازة أو إذن آخر قائم.'**
  String get errOverlappingLeave;

  /// No description provided for @errInsufficientBalance.
  ///
  /// In ar, this message translates to:
  /// **'رصيد الإجازات غير كافٍ لهذا الطلب.'**
  String get errInsufficientBalance;

  /// No description provided for @errInvalidFileType.
  ///
  /// In ar, this message translates to:
  /// **'نوع الملف غير مدعوم. المسموح PDF أو JPG أو PNG فقط.'**
  String get errInvalidFileType;

  /// No description provided for @errFileTooLarge.
  ///
  /// In ar, this message translates to:
  /// **'حجم الملف يتجاوز الحد الأقصى (5 ميجابايت).'**
  String get errFileTooLarge;

  /// No description provided for @errConcurrencyConflict.
  ///
  /// In ar, this message translates to:
  /// **'تم تعديل الطلب من جلسة أخرى. يرجى التحديث والمحاولة.'**
  String get errConcurrencyConflict;

  /// No description provided for @navLeaves.
  ///
  /// In ar, this message translates to:
  /// **'الإجازات'**
  String get navLeaves;

  /// No description provided for @leaveManagementTitle.
  ///
  /// In ar, this message translates to:
  /// **'طلبات الإجازات والأذونات'**
  String get leaveManagementTitle;

  /// No description provided for @leaveBalancesTab.
  ///
  /// In ar, this message translates to:
  /// **'الأرصدة'**
  String get leaveBalancesTab;

  /// No description provided for @leaveRequestsTab.
  ///
  /// In ar, this message translates to:
  /// **'الطلبات'**
  String get leaveRequestsTab;

  /// No description provided for @annualLeaveBalance.
  ///
  /// In ar, this message translates to:
  /// **'الإجازة السنوية'**
  String get annualLeaveBalance;

  /// No description provided for @sickLeaveBalance.
  ///
  /// In ar, this message translates to:
  /// **'الإجازة المرضية'**
  String get sickLeaveBalance;

  /// No description provided for @remainingOfTotal.
  ///
  /// In ar, this message translates to:
  /// **'متبقي {remaining} من {total} يوم'**
  String remainingOfTotal(String remaining, String total);

  /// No description provided for @newLeaveRequestButton.
  ///
  /// In ar, this message translates to:
  /// **'طلب إجازة / إذن'**
  String get newLeaveRequestButton;

  /// No description provided for @leaveTypeLabel.
  ///
  /// In ar, this message translates to:
  /// **'نوع الطلب'**
  String get leaveTypeLabel;

  /// No description provided for @leaveTypeAnnual.
  ///
  /// In ar, this message translates to:
  /// **'إجازة سنوية'**
  String get leaveTypeAnnual;

  /// No description provided for @leaveTypeSick.
  ///
  /// In ar, this message translates to:
  /// **'إجازة مرضية'**
  String get leaveTypeSick;

  /// No description provided for @leaveTypeUnpaid.
  ///
  /// In ar, this message translates to:
  /// **'إجازة بدون راتب'**
  String get leaveTypeUnpaid;

  /// No description provided for @leaveTypeLatePerm.
  ///
  /// In ar, this message translates to:
  /// **'إذن تأخير'**
  String get leaveTypeLatePerm;

  /// No description provided for @leaveTypeEarlyPerm.
  ///
  /// In ar, this message translates to:
  /// **'إذن انصراف مبكر'**
  String get leaveTypeEarlyPerm;

  /// No description provided for @statusPending.
  ///
  /// In ar, this message translates to:
  /// **'قيد المراجعة'**
  String get statusPending;

  /// No description provided for @statusApproved.
  ///
  /// In ar, this message translates to:
  /// **'مقبول'**
  String get statusApproved;

  /// No description provided for @statusRejected.
  ///
  /// In ar, this message translates to:
  /// **'مرفوض'**
  String get statusRejected;

  /// No description provided for @statusCancelled.
  ///
  /// In ar, this message translates to:
  /// **'ملغي'**
  String get statusCancelled;

  /// No description provided for @startDateLabel.
  ///
  /// In ar, this message translates to:
  /// **'من تاريخ'**
  String get startDateLabel;

  /// No description provided for @endDateLabel.
  ///
  /// In ar, this message translates to:
  /// **'إلى تاريخ'**
  String get endDateLabel;

  /// No description provided for @permissionDateLabel.
  ///
  /// In ar, this message translates to:
  /// **'التاريخ'**
  String get permissionDateLabel;

  /// No description provided for @permissionMinutesLabel.
  ///
  /// In ar, this message translates to:
  /// **'المدة (بالدقائق)'**
  String get permissionMinutesLabel;

  /// No description provided for @reasonLabel.
  ///
  /// In ar, this message translates to:
  /// **'السبب'**
  String get reasonLabel;

  /// No description provided for @attachFileButton.
  ///
  /// In ar, this message translates to:
  /// **'إرفاق ملف (PDF/JPG/PNG حتى 5 ميجا)'**
  String get attachFileButton;

  /// No description provided for @viewAttachmentButton.
  ///
  /// In ar, this message translates to:
  /// **'عرض المرفق'**
  String get viewAttachmentButton;

  /// No description provided for @cancelRequestButton.
  ///
  /// In ar, this message translates to:
  /// **'إلغاء الطلب'**
  String get cancelRequestButton;

  /// No description provided for @approveButton.
  ///
  /// In ar, this message translates to:
  /// **'موافقة'**
  String get approveButton;

  /// No description provided for @rejectButton.
  ///
  /// In ar, this message translates to:
  /// **'رفض'**
  String get rejectButton;

  /// No description provided for @rejectionReasonLabel.
  ///
  /// In ar, this message translates to:
  /// **'سبب الرفض (إلزامي)'**
  String get rejectionReasonLabel;

  /// No description provided for @cancelApprovedLeaveButton.
  ///
  /// In ar, this message translates to:
  /// **'إلغاء الإجازة واستعادة الرصيد'**
  String get cancelApprovedLeaveButton;

  /// No description provided for @setBalanceTitle.
  ///
  /// In ar, this message translates to:
  /// **'تعيين رصيد الإجازات'**
  String get setBalanceTitle;

  /// No description provided for @annualTotalDaysLabel.
  ///
  /// In ar, this message translates to:
  /// **'إجمالي أيام السنوية'**
  String get annualTotalDaysLabel;

  /// No description provided for @sickTotalDaysLabel.
  ///
  /// In ar, this message translates to:
  /// **'إجمالي أيام المرضية'**
  String get sickTotalDaysLabel;

  /// No description provided for @noLeaveRequestsFound.
  ///
  /// In ar, this message translates to:
  /// **'لا توجد طلبات إجازة أو أذونات'**
  String get noLeaveRequestsFound;

  /// No description provided for @deductedDaysSummary.
  ///
  /// In ar, this message translates to:
  /// **'أيام مخصومة: {days}'**
  String deductedDaysSummary(String days);

  /// No description provided for @errCorrectionWindow.
  ///
  /// In ar, this message translates to:
  /// **'تاريخ التعديل خارج الفترة المسموح بها (آخر 7 أيام).'**
  String get errCorrectionWindow;

  /// No description provided for @errPendingCorrectionExists.
  ///
  /// In ar, this message translates to:
  /// **'يوجد طلب تصحيح قيد المراجعة لهذا اليوم بالفعل.'**
  String get errPendingCorrectionExists;

  /// No description provided for @correctionRequestsTitle.
  ///
  /// In ar, this message translates to:
  /// **'طلبات تصحيح الحضور'**
  String get correctionRequestsTitle;

  /// No description provided for @newCorrectionButton.
  ///
  /// In ar, this message translates to:
  /// **'طلب تصحيح حضور'**
  String get newCorrectionButton;

  /// No description provided for @originalTimesLabel.
  ///
  /// In ar, this message translates to:
  /// **'المسجل حالياً'**
  String get originalTimesLabel;

  /// No description provided for @proposedTimesLabel.
  ///
  /// In ar, this message translates to:
  /// **'المقترح'**
  String get proposedTimesLabel;

  /// No description provided for @noCorrectionsFound.
  ///
  /// In ar, this message translates to:
  /// **'لا توجد طلبات تصحيح حضور'**
  String get noCorrectionsFound;

  /// No description provided for @correctionWindowDaysLabel.
  ///
  /// In ar, this message translates to:
  /// **'مدة السماح لطلب التصحيح (أيام)'**
  String get correctionWindowDaysLabel;

  /// No description provided for @selectAtLeastOneTime.
  ///
  /// In ar, this message translates to:
  /// **'يرجى تحديد وقت حضور أو انصراف مقترح على الأقل'**
  String get selectAtLeastOneTime;

  /// No description provided for @notificationsTitle.
  ///
  /// In ar, this message translates to:
  /// **'الإشعارات'**
  String get notificationsTitle;

  /// No description provided for @markAllReadButton.
  ///
  /// In ar, this message translates to:
  /// **'تحديد الكل كمقروء'**
  String get markAllReadButton;

  /// No description provided for @noNotificationsFound.
  ///
  /// In ar, this message translates to:
  /// **'لا توجد إشعارات حالياً'**
  String get noNotificationsFound;

  /// No description provided for @unreadBadgeLabel.
  ///
  /// In ar, this message translates to:
  /// **'غير مقروء'**
  String get unreadBadgeLabel;

  /// No description provided for @remindersCardTitle.
  ///
  /// In ar, this message translates to:
  /// **'تذكير الحضور والانصراف اليومي'**
  String get remindersCardTitle;

  /// No description provided for @remindersEnabledLabel.
  ///
  /// In ar, this message translates to:
  /// **'تفعيل التذكير المحلي لمواعيد العمل'**
  String get remindersEnabledLabel;

  /// No description provided for @remindersEnabledSubtitle.
  ///
  /// In ar, this message translates to:
  /// **'يتخطى عطلات نهاية الأسبوع والإجازات الرسمية وإجازاتك المعتمدة'**
  String get remindersEnabledSubtitle;

  /// No description provided for @remindersSyncedMessage.
  ///
  /// In ar, this message translates to:
  /// **'تم مزامنة التذكيرات مع جدول العمل'**
  String get remindersSyncedMessage;

  /// No description provided for @syncRemindersNowButton.
  ///
  /// In ar, this message translates to:
  /// **'مزامنة التذكيرات الآن'**
  String get syncRemindersNowButton;

  /// No description provided for @reminderCheckInTitle.
  ///
  /// In ar, this message translates to:
  /// **'تذكير تسجيل الحضور - حاضر'**
  String get reminderCheckInTitle;

  /// No description provided for @reminderCheckInBody.
  ///
  /// In ar, this message translates to:
  /// **'اقترب موعد بدء العمل. لا تنس تسجيل الحضور من داخل المكتب.'**
  String get reminderCheckInBody;

  /// No description provided for @reminderCheckOutTitle.
  ///
  /// In ar, this message translates to:
  /// **'تذكير تسجيل الانصراف - حاضر'**
  String get reminderCheckOutTitle;

  /// No description provided for @reminderCheckOutBody.
  ///
  /// In ar, this message translates to:
  /// **'انتهى وقت العمل. لا تنس تسجيل الانصراف قبل المغادرة.'**
  String get reminderCheckOutBody;

  /// No description provided for @announcementsTitle.
  ///
  /// In ar, this message translates to:
  /// **'الإعلانات والتعميمات'**
  String get announcementsTitle;

  /// No description provided for @newAnnouncementButton.
  ///
  /// In ar, this message translates to:
  /// **'إعلان جديد'**
  String get newAnnouncementButton;

  /// No description provided for @editAnnouncementTitle.
  ///
  /// In ar, this message translates to:
  /// **'تعديل الإعلان'**
  String get editAnnouncementTitle;

  /// No description provided for @announcementTitleLabel.
  ///
  /// In ar, this message translates to:
  /// **'العنوان'**
  String get announcementTitleLabel;

  /// No description provided for @announcementBodyLabel.
  ///
  /// In ar, this message translates to:
  /// **'نص الإعلان'**
  String get announcementBodyLabel;

  /// No description provided for @pinAnnouncementLabel.
  ///
  /// In ar, this message translates to:
  /// **'تثبيت في الأعلى'**
  String get pinAnnouncementLabel;

  /// No description provided for @pinnedBadge.
  ///
  /// In ar, this message translates to:
  /// **'مثبّت'**
  String get pinnedBadge;

  /// No description provided for @expiryDateLabel.
  ///
  /// In ar, this message translates to:
  /// **'تاريخ الانتهاء (اختياري)'**
  String get expiryDateLabel;

  /// No description provided for @noExpiryLabel.
  ///
  /// In ar, this message translates to:
  /// **'بدون تاريخ انتهاء'**
  String get noExpiryLabel;

  /// No description provided for @clearExpiryButton.
  ///
  /// In ar, this message translates to:
  /// **'إزالة تاريخ الانتهاء'**
  String get clearExpiryButton;

  /// No description provided for @attachImageButton.
  ///
  /// In ar, this message translates to:
  /// **'إرفاق صورة (JPG/PNG حتى 5 ميجا)'**
  String get attachImageButton;

  /// No description provided for @removeImageLabel.
  ///
  /// In ar, this message translates to:
  /// **'حذف الصورة الحالية'**
  String get removeImageLabel;

  /// No description provided for @expiredBadge.
  ///
  /// In ar, this message translates to:
  /// **'منتهي الصلاحية'**
  String get expiredBadge;

  /// No description provided for @noAnnouncementsFound.
  ///
  /// In ar, this message translates to:
  /// **'لا توجد إعلانات حالياً'**
  String get noAnnouncementsFound;

  /// No description provided for @deleteAnnouncementConfirm.
  ///
  /// In ar, this message translates to:
  /// **'هل تريد حذف هذا الإعلان نهائياً؟'**
  String get deleteAnnouncementConfirm;

  /// No description provided for @markAsReadButton.
  ///
  /// In ar, this message translates to:
  /// **'تحديد كمقروء'**
  String get markAsReadButton;

  /// No description provided for @unreadAnnouncementsCount.
  ///
  /// In ar, this message translates to:
  /// **'{count} غير مقروء'**
  String unreadAnnouncementsCount(int count);

  /// No description provided for @saveAnnouncementButton.
  ///
  /// In ar, this message translates to:
  /// **'حفظ ونشر'**
  String get saveAnnouncementButton;

  /// No description provided for @deleteAnnouncementButton.
  ///
  /// In ar, this message translates to:
  /// **'حذف'**
  String get deleteAnnouncementButton;

  /// No description provided for @payrollTitle.
  ///
  /// In ar, this message translates to:
  /// **'الرواتب وكشوف المرتبات'**
  String get payrollTitle;

  /// No description provided for @myPayslipsTitle.
  ///
  /// In ar, this message translates to:
  /// **'قسائم راتبي'**
  String get myPayslipsTitle;

  /// No description provided for @payrollRunsTab.
  ///
  /// In ar, this message translates to:
  /// **'مسير الرواتب'**
  String get payrollRunsTab;

  /// No description provided for @payrollSalariesTab.
  ///
  /// In ar, this message translates to:
  /// **'الرواتب الأساسية'**
  String get payrollSalariesTab;

  /// No description provided for @payrollRulesTab.
  ///
  /// In ar, this message translates to:
  /// **'قواعد الاحتساب'**
  String get payrollRulesTab;

  /// No description provided for @generateDraftButton.
  ///
  /// In ar, this message translates to:
  /// **'إنشاء / تحديث المسودة'**
  String get generateDraftButton;

  /// No description provided for @lockMonthButton.
  ///
  /// In ar, this message translates to:
  /// **'اعتماد وإغلاق الشهر نهائياً'**
  String get lockMonthButton;

  /// No description provided for @lockMonthConfirm.
  ///
  /// In ar, this message translates to:
  /// **'بعد الإغلاق النهائي لا يمكن تعديل رواتب هذا الشهر حتى لو تغيرت الإعدادات أو الحضور لاحقاً. هل تريد المتابعة؟'**
  String get lockMonthConfirm;

  /// No description provided for @exportPayrollButton.
  ///
  /// In ar, this message translates to:
  /// **'تصدير إكسل'**
  String get exportPayrollButton;

  /// No description provided for @draftBadge.
  ///
  /// In ar, this message translates to:
  /// **'مسودة'**
  String get draftBadge;

  /// No description provided for @lockedBadge.
  ///
  /// In ar, this message translates to:
  /// **'معتمد ومغلق'**
  String get lockedBadge;

  /// No description provided for @noPayrollRunYet.
  ///
  /// In ar, this message translates to:
  /// **'لم يتم إنشاء مسير رواتب لهذا الشهر بعد'**
  String get noPayrollRunYet;

  /// No description provided for @noPayslipsFound.
  ///
  /// In ar, this message translates to:
  /// **'لا توجد قسائم رواتب معتمدة حتى الآن'**
  String get noPayslipsFound;

  /// No description provided for @baseSalaryLabel.
  ///
  /// In ar, this message translates to:
  /// **'الراتب الأساسي'**
  String get baseSalaryLabel;

  /// No description provided for @netSalaryLabel.
  ///
  /// In ar, this message translates to:
  /// **'صافي الراتب'**
  String get netSalaryLabel;

  /// No description provided for @currencyLabel.
  ///
  /// In ar, this message translates to:
  /// **'العملة'**
  String get currencyLabel;

  /// No description provided for @effectiveFromLabel.
  ///
  /// In ar, this message translates to:
  /// **'تاريخ السريان'**
  String get effectiveFromLabel;

  /// No description provided for @editSalaryTitle.
  ///
  /// In ar, this message translates to:
  /// **'تحديد راتب الموظف'**
  String get editSalaryTitle;

  /// No description provided for @adjustBonusDeductionButton.
  ///
  /// In ar, this message translates to:
  /// **'تعديل المكافأة / الخصم'**
  String get adjustBonusDeductionButton;

  /// No description provided for @manualBonusLabel.
  ///
  /// In ar, this message translates to:
  /// **'مكافأة إضافية'**
  String get manualBonusLabel;

  /// No description provided for @manualDeductionLabel.
  ///
  /// In ar, this message translates to:
  /// **'خصم إضافي'**
  String get manualDeductionLabel;

  /// No description provided for @adjustmentReasonLabel.
  ///
  /// In ar, this message translates to:
  /// **'سبب التعديل (إلزامي عند إدخال قيمة)'**
  String get adjustmentReasonLabel;

  /// No description provided for @lateDeductionLabel.
  ///
  /// In ar, this message translates to:
  /// **'خصم التأخير'**
  String get lateDeductionLabel;

  /// No description provided for @absenceDeductionLabel.
  ///
  /// In ar, this message translates to:
  /// **'خصم الغياب'**
  String get absenceDeductionLabel;

  /// No description provided for @unpaidLeaveDeductionLabel.
  ///
  /// In ar, this message translates to:
  /// **'خصم الإجازة بدون أجر'**
  String get unpaidLeaveDeductionLabel;

  /// No description provided for @overtimeAmountLabel.
  ///
  /// In ar, this message translates to:
  /// **'بدل الوقت الإضافي'**
  String get overtimeAmountLabel;

  /// No description provided for @dailyDivisorLabel.
  ///
  /// In ar, this message translates to:
  /// **'معامل القسمة اليومي (أيام/شهر)'**
  String get dailyDivisorLabel;

  /// No description provided for @standardDailyHoursLabel.
  ///
  /// In ar, this message translates to:
  /// **'ساعات العمل اليومية القياسية'**
  String get standardDailyHoursLabel;

  /// No description provided for @lateDeductionModeLabel.
  ///
  /// In ar, this message translates to:
  /// **'طريقة خصم التأخير'**
  String get lateDeductionModeLabel;

  /// No description provided for @lateDeductionValueLabel.
  ///
  /// In ar, this message translates to:
  /// **'قيمة / معامل خصم التأخير'**
  String get lateDeductionValueLabel;

  /// No description provided for @absenceFactorLabel.
  ///
  /// In ar, this message translates to:
  /// **'معامل خصم يوم الغياب'**
  String get absenceFactorLabel;

  /// No description provided for @unpaidLeaveFactorLabel.
  ///
  /// In ar, this message translates to:
  /// **'معامل خصم يوم بدون أجر'**
  String get unpaidLeaveFactorLabel;

  /// No description provided for @overtimeThresholdLabel.
  ///
  /// In ar, this message translates to:
  /// **'حد بدء الوقت الإضافي (دقيقة/يوم)'**
  String get overtimeThresholdLabel;

  /// No description provided for @overtimeMultiplierLabel.
  ///
  /// In ar, this message translates to:
  /// **'معامل أجر الوقت الإضافي'**
  String get overtimeMultiplierLabel;

  /// No description provided for @saveRulesButton.
  ///
  /// In ar, this message translates to:
  /// **'حفظ قواعد الرواتب'**
  String get saveRulesButton;

  /// No description provided for @rulesSavedMessage.
  ///
  /// In ar, this message translates to:
  /// **'تم حفظ قواعد الرواتب'**
  String get rulesSavedMessage;

  /// No description provided for @lateModeNone.
  ///
  /// In ar, this message translates to:
  /// **'بدون خصم للتأخير'**
  String get lateModeNone;

  /// No description provided for @lateModeProportional.
  ///
  /// In ar, this message translates to:
  /// **'نسبي لكل دقيقة تأخير'**
  String get lateModeProportional;

  /// No description provided for @lateModeFixed.
  ///
  /// In ar, this message translates to:
  /// **'مبلغ ثابت لكل دقيقة تأخير'**
  String get lateModeFixed;

  /// No description provided for @lateModeGraceExcluded.
  ///
  /// In ar, this message translates to:
  /// **'نسبي بعد فترة السماح'**
  String get lateModeGraceExcluded;

  /// No description provided for @yearLabel.
  ///
  /// In ar, this message translates to:
  /// **'السنة'**
  String get yearLabel;

  /// No description provided for @monthLabel.
  ///
  /// In ar, this message translates to:
  /// **'الشهر'**
  String get monthLabel;

  /// No description provided for @adminNavRequests.
  ///
  /// In ar, this message translates to:
  /// **'الطلبات'**
  String get adminNavRequests;

  /// No description provided for @addOrCorrectAttendanceButton.
  ///
  /// In ar, this message translates to:
  /// **'إضافة / تصحيح حضور'**
  String get addOrCorrectAttendanceButton;

  /// No description provided for @selectEmployeeLabel.
  ///
  /// In ar, this message translates to:
  /// **'الموظف'**
  String get selectEmployeeLabel;

  /// No description provided for @requestApprovedMsg.
  ///
  /// In ar, this message translates to:
  /// **'تمت الموافقة على الطلب'**
  String get requestApprovedMsg;

  /// No description provided for @requestRejectedMsg.
  ///
  /// In ar, this message translates to:
  /// **'تم رفض الطلب'**
  String get requestRejectedMsg;

  /// No description provided for @clearTimeLabel.
  ///
  /// In ar, this message translates to:
  /// **'مسح'**
  String get clearTimeLabel;

  /// No description provided for @errCompanySuspended.
  ///
  /// In ar, this message translates to:
  /// **'تم تعليق حساب الشركة مؤقتاً. تواصل مع إدارة المنصة.'**
  String get errCompanySuspended;

  /// No description provided for @errCompanyDeactivated.
  ///
  /// In ar, this message translates to:
  /// **'تم إيقاف حساب الشركة.'**
  String get errCompanyDeactivated;

  /// No description provided for @errCompanyPending.
  ///
  /// In ar, this message translates to:
  /// **'طلب تسجيل الشركة قيد المراجعة ولم يتم تفعيله بعد.'**
  String get errCompanyPending;

  /// No description provided for @errWebOnlyRole.
  ///
  /// In ar, this message translates to:
  /// **'حسابات إدارة المنصة تستخدم لوحة التحكم عبر الويب فقط.'**
  String get errWebOnlyRole;

  /// No description provided for @errAdminLimitReached.
  ///
  /// In ar, this message translates to:
  /// **'كل شركة لها حسابا إدارة فقط ولا يمكن إنشاء حساب إدارة إضافي.'**
  String get errAdminLimitReached;
}

class _AppLocalizationsDelegate
    extends LocalizationsDelegate<AppLocalizations> {
  const _AppLocalizationsDelegate();

  @override
  Future<AppLocalizations> load(Locale locale) {
    return SynchronousFuture<AppLocalizations>(lookupAppLocalizations(locale));
  }

  @override
  bool isSupported(Locale locale) =>
      <String>['ar', 'en'].contains(locale.languageCode);

  @override
  bool shouldReload(_AppLocalizationsDelegate old) => false;
}

AppLocalizations lookupAppLocalizations(Locale locale) {
  // Lookup logic when only language code is specified.
  switch (locale.languageCode) {
    case 'ar':
      return AppLocalizationsAr();
    case 'en':
      return AppLocalizationsEn();
  }

  throw FlutterError(
    'AppLocalizations.delegate failed to load unsupported locale "$locale". This is likely '
    'an issue with the localizations generation tool. Please file an issue '
    'on GitHub with a reproducible sample app and the gen-l10n configuration '
    'that was used.',
  );
}

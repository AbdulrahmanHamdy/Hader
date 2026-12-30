import 'package:flutter/material.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:hader_mobile/core/network/api_exception.dart';
import 'package:hader_mobile/core/security/biometric_crypto_service.dart';
import 'package:hader_mobile/core/security/secure_storage_service.dart';
import 'package:hader_mobile/core/settings/app_preferences_provider.dart';
import 'package:hader_mobile/features/auth/data/auth_models.dart';
import 'package:hader_mobile/features/auth/presentation/screens/biometric_blocked_screen.dart';
import 'package:hader_mobile/features/auth/presentation/screens/change_password_screen.dart';
import 'package:hader_mobile/features/auth/presentation/screens/login_screen.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';

class _FakeSecureStorage extends SecureStorageService {
  final Map<String, String> _mem = {};

  @override
  Future<void> saveSession({
    required String accessToken,
    required String refreshToken,
    required Map<String, dynamic> userJson,
  }) async {
    _mem['access'] = accessToken;
    _mem['refresh'] = refreshToken;
  }

  @override
  Future<StoredSession?> readSession() async => null;

  @override
  Future<String?> readAccessToken() async => _mem['access'];

  @override
  Future<String?> readRefreshToken() async => _mem['refresh'];

  @override
  Future<void> clearSession() async {
    _mem.remove('access');
    _mem.remove('refresh');
  }

  @override
  Future<void> saveBoundEmail(String email) async => _mem['bound'] = email;

  @override
  Future<String?> readBoundEmail() async => _mem['bound'];

  @override
  Future<void> clearBoundEmail() async => _mem.remove('bound');

  @override
  Future<void> saveLocale(String code) async => _mem['locale'] = code;

  @override
  Future<String?> readLocale() async => _mem['locale'];

  @override
  Future<void> saveThemeMode(String mode) async => _mem['theme'] = mode;

  @override
  Future<String?> readThemeMode() async => _mem['theme'];
}

class _FakeBiometricCrypto extends BiometricCryptoService {
  final BiometricAvailability availability;

  _FakeBiometricCrypto({
    this.availability = BiometricAvailability.available,
  });

  @override
  Future<BiometricAvailability> checkAvailability() async => availability;

  @override
  Future<bool> hasKey(String alias) async => false;
}

Widget _wrapWithApp(Widget child, {
  Locale locale = const Locale('ar'),
  _FakeBiometricCrypto? crypto,
  _FakeSecureStorage? storage,
}) {
  final fakeStorage = storage ?? _FakeSecureStorage();
  final fakeCrypto = crypto ?? _FakeBiometricCrypto();

  return ProviderScope(
    overrides: [
      secureStorageProvider.overrideWithValue(fakeStorage),
      biometricCryptoProvider.overrideWithValue(fakeCrypto),
    ],
    child: MaterialApp(
      locale: locale,
      supportedLocales: const [Locale('ar'), Locale('en')],
      localizationsDelegates: const [
        AppLocalizations.delegate,
        GlobalMaterialLocalizations.delegate,
        GlobalWidgetsLocalizations.delegate,
        GlobalCupertinoLocalizations.delegate,
      ],
      home: child,
    ),
  );
}

void main() {
  test('ChangePasswordScreen strong password validator enforces rules', () {
    expect(ChangePasswordScreen.isStrongPassword('weak'), isFalse);
    expect(ChangePasswordScreen.isStrongPassword('alllowercase1!'), isFalse);
    expect(ChangePasswordScreen.isStrongPassword('NoSpecial123'), isFalse);
    expect(ChangePasswordScreen.isStrongPassword('StrongPass#1'), isTrue);
  });

  test('ApiException maps backend errorCodes to Arabic and English', () async {
    final ar = await AppLocalizations.delegate.load(const Locale('ar'));
    final en = await AppLocalizations.delegate.load(const Locale('en'));

    const ex = ApiException(errorCode: 'OUTSIDE_GEOFENCE', message: 'Outside');
    expect(ex.localizedMessage(ar), ar.errOutsideGeofence);
    expect(ex.localizedMessage(en), en.errOutsideGeofence);

    const suspended = ApiException(errorCode: 'COMPANY_SUSPENDED', message: 'Suspended');
    expect(suspended.localizedMessage(ar), ar.errCompanySuspended);
    expect(suspended.localizedMessage(en), en.errCompanySuspended);

    const webOnly = ApiException(errorCode: 'WEB_ONLY_ROLE', message: 'Web only');
    expect(webOnly.localizedMessage(ar), ar.errWebOnlyRole);
    expect(webOnly.localizedMessage(en), en.errWebOnlyRole);

    final profile = UserProfile.fromJson({
      'id': 'u1',
      'fullName': 'Omar Ali',
      'email': 'omar@delta.test',
      'role': 'Admin',
      'deviceId': 'd1',
      'companyId': 'c1',
      'companyName': 'Delta Tech',
      'adminTier': 'Primary',
    });
    expect(profile.companyId, 'c1');
    expect(profile.companyName, 'Delta Tech');
    expect(profile.adminTier, 'Primary');
  });

  testWidgets('LoginScreen defaults to Arabic RTL and validates empty fields',
      (tester) async {
    await tester.pumpWidget(_wrapWithApp(const LoginScreen()));
    await tester.pumpAndSettle();

    expect(find.text('تسجيل الدخول'), findsWidgets);

    await tester.tap(find.widgetWithText(FilledButton, 'تسجيل الدخول'));
    await tester.pump();

    expect(find.text('هذا الحقل مطلوب'), findsNWidgets(2));
  });

  testWidgets('BiometricBlockedScreen blocks when no hardware biometrics',
      (tester) async {
    final storage = _FakeSecureStorage();
    final crypto = _FakeBiometricCrypto(
      availability: BiometricAvailability.noHardware,
    );

    await tester.pumpWidget(
      _wrapWithApp(
        const BiometricBlockedScreen(),
        locale: const Locale('en'),
        crypto: crypto,
        storage: storage,
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('Biometrics Required'), findsOneWidget);
    expect(
      find.textContaining('does not support the strong biometric hardware'),
      findsOneWidget,
    );
  });
}

import 'dart:convert';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:hader_mobile/core/network/api_exception.dart';
import 'package:hader_mobile/core/network/dio_client.dart';
import 'package:hader_mobile/core/security/biometric_crypto_service.dart';
import 'package:hader_mobile/core/security/secure_storage_service.dart';
import 'package:hader_mobile/core/settings/app_preferences_provider.dart';
import 'package:hader_mobile/features/auth/data/auth_models.dart';
import 'package:hader_mobile/features/auth/data/auth_repository.dart';
import 'package:hader_mobile/features/notifications/presentation/notification_controller.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';

enum AuthStatus {
  initializing,
  biometricBlocked,
  unauthenticated,
  mustChangePassword,
  mustRegisterDevice,
  authenticated,
}

class AuthState {
  final AuthStatus status;
  final BiometricAvailability biometricAvailability;
  final UserProfile? user;
  final String? boundEmail;
  final String? onboardingEmail;
  final String? onboardingToken;
  final bool isBusy;
  final String? errorMessage;

  const AuthState({
    this.status = AuthStatus.initializing,
    this.biometricAvailability = BiometricAvailability.available,
    this.user,
    this.boundEmail,
    this.onboardingEmail,
    this.onboardingToken,
    this.isBusy = false,
    this.errorMessage,
  });

  AuthState copyWith({
    AuthStatus? status,
    BiometricAvailability? biometricAvailability,
    UserProfile? user,
    bool clearUser = false,
    String? boundEmail,
    bool clearBoundEmail = false,
    String? onboardingEmail,
    String? onboardingToken,
    bool? isBusy,
    String? errorMessage,
    bool clearError = false,
  }) {
    return AuthState(
      status: status ?? this.status,
      biometricAvailability: biometricAvailability ?? this.biometricAvailability,
      user: clearUser ? null : (user ?? this.user),
      boundEmail: clearBoundEmail ? null : (boundEmail ?? this.boundEmail),
      onboardingEmail: onboardingEmail ?? this.onboardingEmail,
      onboardingToken: onboardingToken ?? this.onboardingToken,
      isBusy: isBusy ?? this.isBusy,
      errorMessage: clearError ? null : (errorMessage ?? this.errorMessage),
    );
  }
}

final dioClientProvider = Provider<DioClient>((ref) {
  final storage = ref.watch(secureStorageProvider);
  return DioClient(
    storage: storage,
    onSessionExpired: () async {
      await ref.read(authControllerProvider.notifier).handleSessionExpired();
    },
  );
});

final authRepositoryProvider = Provider<AuthRepository>(
  (ref) => AuthRepository(ref.watch(dioClientProvider).dio),
);

final authControllerProvider =
    StateNotifierProvider<AuthController, AuthState>((ref) {
  final storage = ref.watch(secureStorageProvider);
  final crypto = ref.watch(biometricCryptoProvider);
  // Read repo lazily to avoid circular init with dioClientProvider
  return AuthController(ref, storage, crypto);
});

class AuthController extends StateNotifier<AuthState> {
  final Ref _ref;
  final SecureStorageService _storage;
  final BiometricCryptoService _crypto;

  AuthController(this._ref, this._storage, this._crypto)
      : super(const AuthState()) {
    initialize();
  }

  AuthRepository get _repo => _ref.read(authRepositoryProvider);

  Future<void> initialize() async {
    state = state.copyWith(status: AuthStatus.initializing, clearError: true);

    final availability = await _crypto.checkAvailability();
    if (availability != BiometricAvailability.available) {
      state = state.copyWith(
        status: AuthStatus.biometricBlocked,
        biometricAvailability: availability,
      );
      return;
    }

    final storedSession = await _storage.readSession();
    final storedBoundEmail = await _storage.readBoundEmail();

    if (storedSession != null) {
      try {
        final userMap = jsonDecode(storedSession.userJson) as Map<String, dynamic>;
        final user = UserProfile.fromJson(userMap);
        final hasKey = await _crypto.hasKey(
          BiometricCryptoService.keyAliasForEmail(user.email),
        );
        if (hasKey) {
          state = state.copyWith(
            status: AuthStatus.authenticated,
            user: user,
            boundEmail: user.email,
          );
          return;
        }
      } catch (_) {
        await _storage.clearSession();
      }
    }

    String? verifiedBoundEmail;
    if (storedBoundEmail != null) {
      final hasKey = await _crypto.hasKey(
        BiometricCryptoService.keyAliasForEmail(storedBoundEmail),
      );
      if (hasKey) {
        verifiedBoundEmail = storedBoundEmail;
      } else {
        await _storage.clearBoundEmail();
      }
    }

    state = state.copyWith(
      status: AuthStatus.unauthenticated,
      clearUser: true,
      boundEmail: verifiedBoundEmail,
      clearBoundEmail: verifiedBoundEmail == null,
    );
  }

  Future<void> loginWithPassword({
    required String email,
    required String password,
    required AppLocalizations l10n,
  }) async {
    final normalized = email.trim().toLowerCase();
    state = state.copyWith(isBusy: true, clearError: true);

    try {
      final res = await _repo.login(email: normalized, password: password);
      if (res.nextStep == 'CHANGE_PASSWORD') {
        state = state.copyWith(
          status: AuthStatus.mustChangePassword,
          onboardingEmail: normalized,
          onboardingToken: res.onboardingToken,
          isBusy: false,
        );
        return;
      }

      if (res.nextStep == 'REGISTER_DEVICE') {
        state = state.copyWith(
          status: AuthStatus.mustRegisterDevice,
          onboardingEmail: normalized,
          onboardingToken: res.onboardingToken,
          isBusy: false,
        );
        return;
      }

      // BIOMETRIC_CHALLENGE
      await _signAndVerifyLogin(
        email: normalized,
        challengeId: res.challengeId!,
        nonce: res.nonce!,
        l10n: l10n,
      );
    } on ApiException catch (e) {
      state = state.copyWith(isBusy: false, errorMessage: e.localizedMessage(l10n));
    } on BiometricCryptoException catch (e) {
      state = state.copyWith(isBusy: false, errorMessage: _mapCryptoError(e, l10n));
    }
  }

  Future<void> loginWithBiometrics({
    required String email,
    required AppLocalizations l10n,
  }) async {
    final normalized = email.trim().toLowerCase();
    state = state.copyWith(isBusy: true, clearError: true);

    try {
      final challenge = await _repo.requestLoginChallenge(normalized);
      await _signAndVerifyLogin(
        email: normalized,
        challengeId: challenge.challengeId,
        nonce: challenge.nonce,
        l10n: l10n,
      );
    } on ApiException catch (e) {
      state = state.copyWith(isBusy: false, errorMessage: e.localizedMessage(l10n));
    } on BiometricCryptoException catch (e) {
      state = state.copyWith(isBusy: false, errorMessage: _mapCryptoError(e, l10n));
    }
  }

  Future<void> loginWithRecoveryCode({
    required String email,
    required String password,
    required String recoveryCode,
    required AppLocalizations l10n,
  }) async {
    final normalized = email.trim().toLowerCase();
    state = state.copyWith(isBusy: true, clearError: true);

    try {
      final res = await _repo.recoveryLogin(
        email: normalized,
        password: password,
        recoveryCode: recoveryCode,
      );
      await _crypto.deleteKey(BiometricCryptoService.keyAliasForEmail(normalized));

      state = state.copyWith(
        status: res.nextStep == 'CHANGE_PASSWORD'
            ? AuthStatus.mustChangePassword
            : AuthStatus.mustRegisterDevice,
        onboardingEmail: normalized,
        onboardingToken: res.onboardingToken,
        isBusy: false,
      );
    } on ApiException catch (e) {
      state = state.copyWith(isBusy: false, errorMessage: e.localizedMessage(l10n));
    }
  }

  Future<void> submitForcedPasswordChange({
    required String newPassword,
    required AppLocalizations l10n,
  }) async {
    final token = state.onboardingToken;
    if (token == null) {
      state = state.copyWith(status: AuthStatus.unauthenticated);
      return;
    }

    state = state.copyWith(isBusy: true, clearError: true);
    try {
      final res = await _repo.changePassword(
        newPassword: newPassword,
        onboardingToken: token,
      );

      if (res.nextStep == 'REGISTER_DEVICE') {
        state = state.copyWith(
          status: AuthStatus.mustRegisterDevice,
          onboardingToken: res.onboardingToken,
          isBusy: false,
        );
      } else {
        state = state.copyWith(
          status: AuthStatus.unauthenticated,
          isBusy: false,
        );
      }
    } on ApiException catch (e) {
      state = state.copyWith(isBusy: false, errorMessage: e.localizedMessage(l10n));
    }
  }

  Future<void> registerDevice({required AppLocalizations l10n}) async {
    final token = state.onboardingToken;
    final email = state.onboardingEmail;
    if (token == null || email == null) {
      state = state.copyWith(status: AuthStatus.unauthenticated);
      return;
    }

    state = state.copyWith(isBusy: true, clearError: true);
    final alias = BiometricCryptoService.keyAliasForEmail(email);

    try {
      final publicKey = await _crypto.generateKeyPair(alias);
      final reg = await _repo.registerDevice(
        onboardingToken: token,
        publicKey: publicKey,
      );

      final signature = await _crypto.signChallenge(
        alias: alias,
        nonce: reg.nonce,
        promptTitle: l10n.biometricPromptTitle,
        promptSubtitle: l10n.biometricPromptRegister,
        cancelLabel: l10n.cancelLabel,
      );

      final tokens = await _repo.verifyChallenge(
        challengeId: reg.challengeId,
        signature: signature,
        onboardingToken: token,
      );

      await _storage.saveSession(
        accessToken: tokens.accessToken,
        refreshToken: tokens.refreshToken,
        userJson: tokens.rawUserJson,
      );
      await _storage.saveBoundEmail(email);

      state = state.copyWith(
        status: AuthStatus.authenticated,
        user: tokens.user,
        boundEmail: email,
        isBusy: false,
      );
    } on ApiException catch (e) {
      await _crypto.deleteKey(alias);
      state = state.copyWith(isBusy: false, errorMessage: e.localizedMessage(l10n));
    } on BiometricCryptoException catch (e) {
      await _crypto.deleteKey(alias);
      state = state.copyWith(isBusy: false, errorMessage: _mapCryptoError(e, l10n));
    }
  }

  Future<void> logout() async {
    final refresh = await _storage.readRefreshToken();
    await _repo.logout(refresh);
    await _storage.clearSession();
    await _ref.read(notificationControllerProvider.notifier).onSignedOut();
    state = state.copyWith(
      status: AuthStatus.unauthenticated,
      clearUser: true,
      clearError: true,
    );
  }

  Future<void> switchAccount() async {
    await _storage.clearSession();
    await _storage.clearBoundEmail();
    await _ref.read(notificationControllerProvider.notifier).onSignedOut();
    state = state.copyWith(
      status: AuthStatus.unauthenticated,
      clearUser: true,
      clearBoundEmail: true,
      clearError: true,
    );
  }

  Future<void> handleSessionExpired() async {
    await _storage.clearSession();
    await _ref.read(notificationControllerProvider.notifier).onSignedOut();
    if (state.status == AuthStatus.authenticated) {
      state = state.copyWith(
        status: AuthStatus.unauthenticated,
        clearUser: true,
      );
    }
  }

  void clearError() {
    if (state.errorMessage != null) {
      state = state.copyWith(clearError: true);
    }
  }

  Future<void> _signAndVerifyLogin({
    required String email,
    required String challengeId,
    required String nonce,
    required AppLocalizations l10n,
  }) async {
    final alias = BiometricCryptoService.keyAliasForEmail(email);
    final signature = await _crypto.signChallenge(
      alias: alias,
      nonce: nonce,
      promptTitle: l10n.biometricPromptTitle,
      promptSubtitle: l10n.biometricPromptLogin,
      cancelLabel: l10n.cancelLabel,
    );

    final tokens = await _repo.verifyChallenge(
      challengeId: challengeId,
      signature: signature,
    );

    await _storage.saveSession(
      accessToken: tokens.accessToken,
      refreshToken: tokens.refreshToken,
      userJson: tokens.rawUserJson,
    );
    await _storage.saveBoundEmail(email);

    state = state.copyWith(
      status: AuthStatus.authenticated,
      user: tokens.user,
      boundEmail: email,
      isBusy: false,
    );
  }

  String _mapCryptoError(BiometricCryptoException e, AppLocalizations l10n) {
    switch (e.code) {
      case BiometricSignErrorCode.keyInvalidated:
      case BiometricSignErrorCode.keyNotFound:
        _storage.clearBoundEmail();
        state = state.copyWith(clearBoundEmail: true);
        return l10n.biometricKeyInvalidated;
      case BiometricSignErrorCode.cancelled:
        return l10n.biometricCancelled;
      case BiometricSignErrorCode.lockout:
        return l10n.biometricLockout;
      case BiometricSignErrorCode.failed:
        return e.message;
    }
  }
}

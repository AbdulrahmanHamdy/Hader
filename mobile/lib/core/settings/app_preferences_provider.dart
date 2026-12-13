import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:hader_mobile/core/security/biometric_crypto_service.dart';
import 'package:hader_mobile/core/security/secure_storage_service.dart';

final secureStorageProvider = Provider<SecureStorageService>(
  (ref) => SecureStorageService(),
);

final biometricCryptoProvider = Provider<BiometricCryptoService>(
  (ref) => BiometricCryptoService(),
);

class AppPreferencesState {
  final Locale locale;
  final ThemeMode themeMode;

  const AppPreferencesState({
    this.locale = const Locale('ar'),
    this.themeMode = ThemeMode.system,
  });

  AppPreferencesState copyWith({Locale? locale, ThemeMode? themeMode}) {
    return AppPreferencesState(
      locale: locale ?? this.locale,
      themeMode: themeMode ?? this.themeMode,
    );
  }
}

class AppPreferencesNotifier extends StateNotifier<AppPreferencesState> {
  final SecureStorageService _storage;

  AppPreferencesNotifier(this._storage) : super(const AppPreferencesState()) {
    _load();
  }

  Future<void> _load() async {
    final lang = await _storage.readLocale();
    final theme = await _storage.readThemeMode();
    state = AppPreferencesState(
      locale: Locale(lang == 'en' ? 'en' : 'ar'),
      themeMode: switch (theme) {
        'light' => ThemeMode.light,
        'dark' => ThemeMode.dark,
        _ => ThemeMode.system,
      },
    );
  }

  Future<void> toggleLocale() async {
    final next = state.locale.languageCode == 'ar' ? 'en' : 'ar';
    state = state.copyWith(locale: Locale(next));
    await _storage.saveLocale(next);
  }

  Future<void> cycleThemeMode() async {
    final next = switch (state.themeMode) {
      ThemeMode.system => ThemeMode.light,
      ThemeMode.light => ThemeMode.dark,
      ThemeMode.dark => ThemeMode.system,
    };
    state = state.copyWith(themeMode: next);
    await _storage.saveThemeMode(next.name);
  }
}

final appPreferencesProvider =
    StateNotifierProvider<AppPreferencesNotifier, AppPreferencesState>(
  (ref) => AppPreferencesNotifier(ref.watch(secureStorageProvider)),
);

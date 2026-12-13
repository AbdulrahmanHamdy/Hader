import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:hader_mobile/core/settings/app_preferences_provider.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';

class AppControlsActions extends ConsumerWidget {
  const AppControlsActions({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final prefs = ref.watch(appPreferencesProvider);
    final notifier = ref.read(appPreferencesProvider.notifier);
    final l10n = AppLocalizations.of(context);

    final themeIcon = switch (prefs.themeMode) {
      ThemeMode.light => Icons.light_mode_outlined,
      ThemeMode.dark => Icons.dark_mode_outlined,
      ThemeMode.system => Icons.brightness_auto_outlined,
    };

    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        TextButton.icon(
          onPressed: notifier.toggleLocale,
          icon: const Icon(Icons.language, size: 18),
          label: Text(
            prefs.locale.languageCode == 'ar'
                ? l10n.languageEnglish
                : l10n.languageArabic,
          ),
        ),
        IconButton(
          tooltip: l10n.themeSystem,
          onPressed: notifier.cycleThemeMode,
          icon: Icon(themeIcon),
        ),
      ],
    );
  }
}

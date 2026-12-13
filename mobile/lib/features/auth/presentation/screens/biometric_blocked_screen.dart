import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:hader_mobile/core/security/biometric_crypto_service.dart';
import 'package:hader_mobile/features/auth/presentation/auth_controller.dart';
import 'package:hader_mobile/features/auth/presentation/widgets/app_controls_bar.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';

class BiometricBlockedScreen extends ConsumerWidget {
  const BiometricBlockedScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final authState = ref.watch(authControllerProvider);
    final theme = Theme.of(context);

    final reason = switch (authState.biometricAvailability) {
      BiometricAvailability.noHardware => l10n.biometricNoHardware,
      BiometricAvailability.noneEnrolled => l10n.biometricNoneEnrolled,
      _ => l10n.biometricUnavailable,
    };

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.appTitle),
        actions: const [AppControlsActions()],
      ),
      body: Center(
        child: Padding(
          padding: const EdgeInsets.all(24),
          child: ConstrainedBox(
            constraints: const BoxConstraints(maxWidth: 420),
            child: Card(
              child: Padding(
                padding: const EdgeInsets.all(24),
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Icon(
                      Icons.fingerprint_outlined,
                      size: 64,
                      color: theme.colorScheme.error,
                    ),
                    const SizedBox(height: 16),
                    Text(
                      l10n.biometricBlockedTitle,
                      style: theme.textTheme.headlineSmall,
                      textAlign: TextAlign.center,
                    ),
                    const SizedBox(height: 12),
                    Text(
                      reason,
                      style: theme.textTheme.bodyMedium,
                      textAlign: TextAlign.center,
                    ),
                    const SizedBox(height: 24),
                    FilledButton.icon(
                      onPressed: () =>
                          ref.read(authControllerProvider.notifier).initialize(),
                      icon: const Icon(Icons.refresh),
                      label: Text(l10n.retryCheck),
                    ),
                  ],
                ),
              ),
            ),
          ),
        ),
      ),
    );
  }
}

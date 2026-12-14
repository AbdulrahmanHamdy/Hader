import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:hader_mobile/features/auth/presentation/auth_controller.dart';
import 'package:hader_mobile/features/auth/presentation/screens/change_password_screen.dart';
import 'package:hader_mobile/features/employee/presentation/employee_controller.dart';
import 'package:hader_mobile/features/notifications/presentation/notification_controller.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';

class EmployeeAccountTab extends ConsumerStatefulWidget {
  const EmployeeAccountTab({super.key});

  @override
  ConsumerState<EmployeeAccountTab> createState() => _EmployeeAccountTabState();
}

class _EmployeeAccountTabState extends ConsumerState<EmployeeAccountTab> {
  final _formKey = GlobalKey<FormState>();
  final _currentCtrl = TextEditingController();
  final _newCtrl = TextEditingController();
  final _confirmCtrl = TextEditingController();

  @override
  void dispose() {
    _currentCtrl.dispose();
    _newCtrl.dispose();
    _confirmCtrl.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final user = ref.watch(authControllerProvider).user;
    final state = ref.watch(employeeControllerProvider);
    final notifier = ref.read(employeeControllerProvider.notifier);
    final notifState = ref.watch(notificationControllerProvider);
    final notifNotifier = ref.read(notificationControllerProvider.notifier);
    final office = state.status?.office;
    final theme = Theme.of(context);

    return ListView(
      padding: const EdgeInsets.all(16),
      children: [
        Card(
          child: Padding(
            padding: const EdgeInsets.all(16),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  l10n.accountInfoTitle,
                  style: theme.textTheme.titleMedium?.copyWith(
                    fontWeight: FontWeight.bold,
                  ),
                ),
                const SizedBox(height: 12),
                ListTile(
                  contentPadding: EdgeInsets.zero,
                  leading: const Icon(Icons.person_outline),
                  title: Text(user?.fullName ?? ''),
                  subtitle: Text(user?.email ?? ''),
                ),
                if (user?.jobTitle != null && user!.jobTitle!.isNotEmpty)
                  ListTile(
                    contentPadding: EdgeInsets.zero,
                    leading: const Icon(Icons.work_outline),
                    title: Text(l10n.jobTitleLabel),
                    subtitle: Text(user.jobTitle!),
                  ),
                if (office != null)
                  ListTile(
                    contentPadding: EdgeInsets.zero,
                    leading: const Icon(Icons.schedule_outlined),
                    title: Text(l10n.workScheduleLabel),
                    subtitle: Text(
                      '${office.workStartTime} - ${office.workEndTime} (${office.timeZoneId})',
                    ),
                  ),
                const Divider(),
                ListTile(
                  contentPadding: EdgeInsets.zero,
                  leading: const Icon(Icons.receipt_long_outlined),
                  title: Text(l10n.myPayslipsTitle),
                  trailing: const Icon(Icons.chevron_right),
                  onTap: () => context.push('/employee/payslips'),
                ),
              ],
            ),
          ),
        ),
        const SizedBox(height: 16),
        Card(
          child: Padding(
            padding: const EdgeInsets.all(16),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Text(
                  l10n.remindersCardTitle,
                  style: theme.textTheme.titleMedium?.copyWith(
                    fontWeight: FontWeight.bold,
                  ),
                ),
                SwitchListTile(
                  contentPadding: EdgeInsets.zero,
                  title: Text(l10n.remindersEnabledLabel),
                  subtitle: Text(l10n.remindersEnabledSubtitle),
                  value: notifState.remindersEnabled,
                  onChanged: (v) => notifNotifier.setRemindersEnabled(v, l10n),
                ),
                if (notifState.feedbackMessage != null) ...[
                  Text(
                    notifState.feedbackMessage!,
                    style: TextStyle(color: theme.colorScheme.primary),
                  ),
                  const SizedBox(height: 8),
                ],
                OutlinedButton.icon(
                  onPressed: notifState.remindersEnabled
                      ? () =>
                          notifNotifier.syncReminders(l10n, showFeedback: true)
                      : null,
                  icon: const Icon(Icons.sync),
                  label: Text(l10n.syncRemindersNowButton),
                ),
              ],
            ),
          ),
        ),
        const SizedBox(height: 16),
        Card(
          child: Padding(
            padding: const EdgeInsets.all(16),
            child: Form(
              key: _formKey,
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Text(
                    l10n.changeOwnPasswordTitle,
                    style: theme.textTheme.titleMedium?.copyWith(
                      fontWeight: FontWeight.bold,
                    ),
                  ),
                  const SizedBox(height: 6),
                  Text(
                    l10n.passwordRulesHint,
                    style: theme.textTheme.bodySmall,
                  ),
                  const SizedBox(height: 14),
                  if (state.errorMessage != null) ...[
                    Text(
                      state.errorMessage!,
                      style: TextStyle(color: theme.colorScheme.error),
                    ),
                    const SizedBox(height: 10),
                  ],
                  if (state.feedbackMessage != null) ...[
                    Text(
                      state.feedbackMessage!,
                      style: TextStyle(color: theme.colorScheme.primary),
                    ),
                    const SizedBox(height: 10),
                  ],
                  TextFormField(
                    controller: _currentCtrl,
                    obscureText: true,
                    decoration: InputDecoration(
                      labelText: l10n.currentPasswordLabel,
                      prefixIcon: const Icon(Icons.lock_outline),
                    ),
                    validator: (v) =>
                        (v == null || v.isEmpty) ? l10n.validationRequired : null,
                  ),
                  const SizedBox(height: 12),
                  TextFormField(
                    controller: _newCtrl,
                    obscureText: true,
                    decoration: InputDecoration(
                      labelText: l10n.newPasswordLabel,
                      prefixIcon: const Icon(Icons.lock_reset),
                    ),
                    validator: (v) {
                      if (v == null || v.isEmpty) return l10n.validationRequired;
                      if (!ChangePasswordScreen.isStrongPassword(v)) {
                        return l10n.validationWeakPassword;
                      }
                      return null;
                    },
                  ),
                  const SizedBox(height: 12),
                  TextFormField(
                    controller: _confirmCtrl,
                    obscureText: true,
                    decoration: InputDecoration(
                      labelText: l10n.confirmPasswordLabel,
                      prefixIcon: const Icon(Icons.lock_outline),
                    ),
                    validator: (v) => v != _newCtrl.text
                        ? l10n.validationPasswordMismatch
                        : null,
                  ),
                  const SizedBox(height: 16),
                  FilledButton(
                    onPressed: state.isActionBusy
                        ? null
                        : () async {
                            if (!_formKey.currentState!.validate()) return;
                            final ok = await notifier.changeOwnPassword(
                              currentPassword: _currentCtrl.text,
                              newPassword: _newCtrl.text,
                              l10n: l10n,
                            );
                            if (ok) {
                              _currentCtrl.clear();
                              _newCtrl.clear();
                              _confirmCtrl.clear();
                            }
                          },
                    child: Text(l10n.savePasswordButton),
                  ),
                ],
              ),
            ),
          ),
        ),
        const SizedBox(height: 16),
        OutlinedButton.icon(
          onPressed: () => ref.read(authControllerProvider.notifier).logout(),
          icon: const Icon(Icons.logout),
          label: Text(l10n.logoutButton),
        ),
      ],
    );
  }
}

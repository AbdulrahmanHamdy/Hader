import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:hader_mobile/core/network/api_exception.dart';
import 'package:hader_mobile/features/admin/data/admin_models.dart';
import 'package:hader_mobile/features/admin/presentation/admin_controller.dart';
import 'package:hader_mobile/features/auth/data/auth_models.dart';
import 'package:hader_mobile/features/auth/presentation/screens/change_password_screen.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';

class AdminEmployeesTab extends ConsumerStatefulWidget {
  const AdminEmployeesTab({super.key});

  @override
  ConsumerState<AdminEmployeesTab> createState() => _AdminEmployeesTabState();
}

class _AdminEmployeesTabState extends ConsumerState<AdminEmployeesTab> {
  final _searchCtrl = TextEditingController();

  @override
  void dispose() {
    _searchCtrl.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final state = ref.watch(adminControllerProvider);
    final notifier = ref.read(adminControllerProvider.notifier);

    return Scaffold(
      floatingActionButton: FloatingActionButton.extended(
        onPressed: () => _openEmployeeDialog(context, l10n),
        icon: const Icon(Icons.person_add_alt_1),
        label: Text(l10n.createEmployeeTitle),
      ),
      body: Column(
        children: [
          Padding(
            padding: const EdgeInsets.fromLTRB(16, 12, 16, 8),
            child: TextField(
              controller: _searchCtrl,
              decoration: InputDecoration(
                hintText: l10n.searchEmployeesHint,
                prefixIcon: const Icon(Icons.search),
                suffixIcon: _searchCtrl.text.isNotEmpty
                    ? IconButton(
                        onPressed: () {
                          _searchCtrl.clear();
                          notifier.searchEmployees(search: '', l10n: l10n);
                        },
                        icon: const Icon(Icons.clear),
                      )
                    : null,
              ),
              onChanged: (v) => notifier.searchEmployees(search: v, l10n: l10n),
            ),
          ),
          Padding(
            padding: const EdgeInsets.symmetric(horizontal: 16),
            child: Row(
              children: [
                FilterChip(
                  label: Text(l10n.allFilter),
                  selected: state.employeeActiveFilter == null,
                  onSelected: (_) => notifier.searchEmployees(
                    clearActiveFilter: true,
                    l10n: l10n,
                  ),
                ),
                const SizedBox(width: 8),
                FilterChip(
                  label: Text(l10n.activeOnly),
                  selected: state.employeeActiveFilter == true,
                  onSelected: (_) =>
                      notifier.searchEmployees(isActive: true, l10n: l10n),
                ),
                const SizedBox(width: 8),
                FilterChip(
                  label: Text(l10n.inactiveOnly),
                  selected: state.employeeActiveFilter == false,
                  onSelected: (_) =>
                      notifier.searchEmployees(isActive: false, l10n: l10n),
                ),
              ],
            ),
          ),
          const SizedBox(height: 8),
          Expanded(
            child: RefreshIndicator(
              onRefresh: () => notifier.searchEmployees(l10n: l10n),
              child: ListView.builder(
                padding: const EdgeInsets.fromLTRB(16, 4, 16, 88),
                itemCount: state.employees.length,
                itemBuilder: (context, idx) {
                  final emp = state.employees[idx];
                  return Card(
                    margin: const EdgeInsets.only(bottom: 10),
                    child: ListTile(
                      onTap: () => _openEmployeeActions(context, emp, l10n),
                      leading: CircleAvatar(
                        child: Icon(
                          emp.role == UserRole.admin
                              ? Icons.admin_panel_settings_outlined
                              : Icons.person_outline,
                        ),
                      ),
                      title: Text(
                        emp.fullName,
                        style: const TextStyle(fontWeight: FontWeight.w600),
                      ),
                      subtitle: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Text(emp.email),
                          const SizedBox(height: 4),
                          Wrap(
                            spacing: 6,
                            children: [
                              Chip(
                                visualDensity: VisualDensity.compact,
                                label: Text(
                                  emp.role == UserRole.admin
                                      ? l10n.roleAdmin
                                      : l10n.roleEmployee,
                                ),
                              ),
                              Chip(
                                visualDensity: VisualDensity.compact,
                                label: Text(
                                  emp.hasActiveDevice
                                      ? l10n.deviceBoundLabel
                                      : l10n.noDeviceBoundLabel,
                                ),
                              ),
                              if (!emp.isActive)
                                Chip(
                                  visualDensity: VisualDensity.compact,
                                  backgroundColor:
                                      Theme.of(context).colorScheme.errorContainer,
                                  label: Text(l10n.inactiveOnly),
                                ),
                            ],
                          ),
                        ],
                      ),
                      trailing: const Icon(Icons.more_vert),
                    ),
                  );
                },
              ),
            ),
          ),
        ],
      ),
    );
  }

  Future<void> _openEmployeeDialog(
    BuildContext context,
    AppLocalizations l10n, {
    EmployeeListItem? existing,
  }) async {
    final formKey = GlobalKey<FormState>();
    final nameCtrl = TextEditingController(text: existing?.fullName ?? '');
    final emailCtrl = TextEditingController(text: existing?.email ?? '');
    final phoneCtrl = TextEditingController(text: existing?.phone ?? '');
    final jobCtrl = TextEditingController(text: existing?.jobTitle ?? '');
    final passCtrl = TextEditingController();
    var role = existing?.role ?? UserRole.employee;

    final saved = await showDialog<bool>(
      context: context,
      builder: (ctx) => StatefulBuilder(
        builder: (ctx, setLocal) => AlertDialog(
          title: Text(
            existing == null ? l10n.createEmployeeTitle : l10n.editEmployeeTitle,
          ),
          content: SingleChildScrollView(
            child: Form(
              key: formKey,
              child: Column(
                mainAxisSize: MainAxisSize.min,
                children: [
                  TextFormField(
                    controller: nameCtrl,
                    decoration: InputDecoration(labelText: l10n.fullNameLabel),
                    validator: (v) =>
                        (v == null || v.trim().isEmpty) ? l10n.validationRequired : null,
                  ),
                  const SizedBox(height: 10),
                  TextFormField(
                    controller: emailCtrl,
                    keyboardType: TextInputType.emailAddress,
                    decoration: InputDecoration(labelText: l10n.emailLabel),
                    validator: (v) => (v == null || !v.contains('@'))
                        ? l10n.validationInvalidEmail
                        : null,
                  ),
                  const SizedBox(height: 10),
                  TextFormField(
                    controller: phoneCtrl,
                    keyboardType: TextInputType.phone,
                    decoration: InputDecoration(labelText: l10n.phoneLabel),
                  ),
                  const SizedBox(height: 10),
                  TextFormField(
                    controller: jobCtrl,
                    decoration: InputDecoration(labelText: l10n.jobTitleLabel),
                  ),
                  const SizedBox(height: 10),
                  DropdownButtonFormField<UserRole>(
                    value: role,
                    decoration: InputDecoration(labelText: l10n.roleLabel),
                    items: [
                      DropdownMenuItem(
                        value: UserRole.employee,
                        child: Text(l10n.roleEmployee),
                      ),
                      DropdownMenuItem(
                        value: UserRole.admin,
                        child: Text(l10n.roleAdmin),
                      ),
                    ],
                    onChanged: (v) => setLocal(() => role = v ?? UserRole.employee),
                  ),
                  if (existing == null) ...[
                    const SizedBox(height: 10),
                    TextFormField(
                      controller: passCtrl,
                      obscureText: true,
                      decoration: InputDecoration(
                        labelText: l10n.temporaryPasswordLabel,
                        helperText: l10n.passwordRulesHint,
                        helperMaxLines: 2,
                      ),
                      validator: (v) =>
                          (v == null || !ChangePasswordScreen.isStrongPassword(v))
                              ? l10n.validationWeakPassword
                              : null,
                    ),
                  ],
                ],
              ),
            ),
          ),
          actions: [
            TextButton(
              onPressed: () => Navigator.of(ctx).pop(false),
              child: Text(l10n.cancelLabel),
            ),
            FilledButton(
              onPressed: () async {
                if (!formKey.currentState!.validate()) return;
                try {
                  final repo = ref.read(adminRepositoryProvider);
                  if (existing == null) {
                    await repo.createEmployee(
                      fullName: nameCtrl.text,
                      email: emailCtrl.text,
                      phone: phoneCtrl.text,
                      role: role,
                      jobTitle: jobCtrl.text,
                      temporaryPassword: passCtrl.text,
                    );
                  } else {
                    await repo.updateEmployee(
                      existing.id,
                      fullName: nameCtrl.text,
                      email: emailCtrl.text,
                      phone: phoneCtrl.text,
                      role: role,
                      jobTitle: jobCtrl.text,
                    );
                  }
                  if (ctx.mounted) Navigator.of(ctx).pop(true);
                } on ApiException catch (e) {
                  if (ctx.mounted) {
                    ScaffoldMessenger.of(ctx).showSnackBar(
                      SnackBar(content: Text(e.localizedMessage(l10n))),
                    );
                  }
                }
              },
              child: Text(l10n.saveButton),
            ),
          ],
        ),
      ),
    );

    if (saved == true) {
      await ref.read(adminControllerProvider.notifier).searchEmployees(l10n: l10n);
      await ref.read(adminControllerProvider.notifier).refreshDashboard(l10n);
    }
  }

  Future<void> _openEmployeeActions(
    BuildContext context,
    EmployeeListItem emp,
    AppLocalizations l10n,
  ) async {
    final repo = ref.read(adminRepositoryProvider);
    final notifier = ref.read(adminControllerProvider.notifier);

    await showModalBottomSheet<void>(
      context: context,
      showDragHandle: true,
      builder: (ctx) => SafeArea(
        child: Padding(
          padding: const EdgeInsets.fromLTRB(16, 0, 16, 16),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              ListTile(
                title: Text(
                  emp.fullName,
                  style: const TextStyle(fontWeight: FontWeight.bold),
                ),
                subtitle: Text(emp.email),
              ),
              ListTile(
                leading: const Icon(Icons.edit_outlined),
                title: Text(l10n.editEmployeeTitle),
                onTap: () {
                  Navigator.of(ctx).pop();
                  _openEmployeeDialog(context, l10n, existing: emp);
                },
              ),
              SwitchListTile(
                secondary: const Icon(Icons.verified_user_outlined),
                title: Text(l10n.activeStatusLabel),
                value: emp.isActive,
                onChanged: (val) async {
                  Navigator.of(ctx).pop();
                  try {
                    await repo.updateEmployeeStatus(emp.id, val);
                    await notifier.searchEmployees(l10n: l10n);
                    await notifier.refreshDashboard(l10n);
                  } on ApiException catch (e) {
                    if (context.mounted) {
                      ScaffoldMessenger.of(context).showSnackBar(
                        SnackBar(content: Text(e.localizedMessage(l10n))),
                      );
                    }
                  }
                },
              ),
              ListTile(
                leading: const Icon(Icons.lock_reset_outlined),
                title: Text(l10n.resetPasswordButton),
                onTap: () {
                  Navigator.of(ctx).pop();
                  _resetPasswordDialog(context, emp, l10n);
                },
              ),
              ListTile(
                leading: Icon(
                  Icons.phonelink_erase_outlined,
                  color: Theme.of(context).colorScheme.error,
                ),
                title: Text(l10n.resetDeviceButton),
                onTap: () {
                  Navigator.of(ctx).pop();
                  _confirmResetDevice(context, emp, l10n);
                },
              ),
            ],
          ),
        ),
      ),
    );
  }

  Future<void> _resetPasswordDialog(
    BuildContext context,
    EmployeeListItem emp,
    AppLocalizations l10n,
  ) async {
    final formKey = GlobalKey<FormState>();
    final passCtrl = TextEditingController();

    await showDialog<void>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(l10n.resetPasswordButton),
        content: Form(
          key: formKey,
          child: TextFormField(
            controller: passCtrl,
            obscureText: true,
            decoration: InputDecoration(
              labelText: l10n.temporaryPasswordLabel,
              helperText: l10n.passwordRulesHint,
              helperMaxLines: 2,
            ),
            validator: (v) =>
                (v == null || !ChangePasswordScreen.isStrongPassword(v))
                    ? l10n.validationWeakPassword
                    : null,
          ),
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.of(ctx).pop(),
            child: Text(l10n.cancelLabel),
          ),
          FilledButton(
            onPressed: () async {
              if (!formKey.currentState!.validate()) return;
              try {
                await ref
                    .read(adminRepositoryProvider)
                    .resetEmployeePassword(emp.id, passCtrl.text);
                if (ctx.mounted) Navigator.of(ctx).pop();
                if (context.mounted) {
                  ScaffoldMessenger.of(context).showSnackBar(
                    SnackBar(content: Text(l10n.actionSuccessMsg)),
                  );
                }
                await ref
                    .read(adminControllerProvider.notifier)
                    .searchEmployees(l10n: l10n);
              } on ApiException catch (e) {
                if (ctx.mounted) {
                  ScaffoldMessenger.of(ctx).showSnackBar(
                    SnackBar(content: Text(e.localizedMessage(l10n))),
                  );
                }
              }
            },
            child: Text(l10n.saveButton),
          ),
        ],
      ),
    );
  }

  Future<void> _confirmResetDevice(
    BuildContext context,
    EmployeeListItem emp,
    AppLocalizations l10n,
  ) async {
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(l10n.resetDeviceButton),
        content: Text(l10n.resetDeviceConfirm),
        actions: [
          TextButton(
            onPressed: () => Navigator.of(ctx).pop(false),
            child: Text(l10n.cancelLabel),
          ),
          FilledButton(
            onPressed: () => Navigator.of(ctx).pop(true),
            child: Text(l10n.confirmButton),
          ),
        ],
      ),
    );

    if (confirmed == true) {
      try {
        await ref.read(adminRepositoryProvider).resetEmployeeDevice(emp.id);
        await ref
            .read(adminControllerProvider.notifier)
            .searchEmployees(l10n: l10n);
        if (context.mounted) {
          ScaffoldMessenger.of(context).showSnackBar(
            SnackBar(content: Text(l10n.actionSuccessMsg)),
          );
        }
      } on ApiException catch (e) {
        if (context.mounted) {
          ScaffoldMessenger.of(context).showSnackBar(
            SnackBar(content: Text(e.localizedMessage(l10n))),
          );
        }
      }
    }
  }
}

import 'dart:io';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:hader_mobile/core/network/api_exception.dart';
import 'package:hader_mobile/features/payroll/data/payroll_models.dart';
import 'package:hader_mobile/features/payroll/presentation/payroll_controller.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';
import 'package:intl/intl.dart';
import 'package:path_provider/path_provider.dart';
import 'package:share_plus/share_plus.dart';

class AdminPayrollScreen extends ConsumerStatefulWidget {
  const AdminPayrollScreen({super.key});

  @override
  ConsumerState<AdminPayrollScreen> createState() => _AdminPayrollScreenState();
}

class _AdminPayrollScreenState extends ConsumerState<AdminPayrollScreen> {
  bool _initialized = false;

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    if (!_initialized) {
      _initialized = true;
      final l10n = AppLocalizations.of(context);
      Future.microtask(
        () => ref.read(adminPayrollControllerProvider.notifier).loadAll(l10n),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final state = ref.watch(adminPayrollControllerProvider);

    return DefaultTabController(
      length: 3,
      child: Scaffold(
        appBar: AppBar(
          title: Text(l10n.payrollTitle),
          bottom: TabBar(
            tabs: [
              Tab(text: l10n.payrollRunsTab),
              Tab(text: l10n.payrollSalariesTab),
              Tab(text: l10n.payrollRulesTab),
            ],
          ),
        ),
        body: state.isLoading && state.rules == null
            ? const Center(child: CircularProgressIndicator())
            : state.errorMessage != null && state.rules == null
                ? Center(
                    child: Padding(
                      padding: const EdgeInsets.all(24),
                      child: Column(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          Icon(
                            Icons.error_outline,
                            size: 48,
                            color: Theme.of(context).colorScheme.error,
                          ),
                          const SizedBox(height: 12),
                          Text(state.errorMessage!, textAlign: TextAlign.center),
                          const SizedBox(height: 12),
                          FilledButton(
                            onPressed: () => ref
                                .read(adminPayrollControllerProvider.notifier)
                                .loadAll(l10n),
                            child: Text(l10n.retryCheck),
                          ),
                        ],
                      ),
                    ),
                  )
                : const TabBarView(
                    children: [
                      _RunsTab(),
                      _SalariesTab(),
                      _RulesTab(),
                    ],
                  ),
      ),
    );
  }
}

class _RunsTab extends ConsumerWidget {
  const _RunsTab();

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final state = ref.watch(adminPayrollControllerProvider);
    final notifier = ref.read(adminPayrollControllerProvider.notifier);
    final theme = Theme.of(context);
    final run = state.currentRun;
    final isLocked = run?.status == PayrollRunStatus.locked;

    return ListView(
      padding: const EdgeInsets.all(16),
      children: [
        if (state.errorMessage != null) ...[
          Container(
            padding: const EdgeInsets.all(12),
            decoration: BoxDecoration(
              color: theme.colorScheme.errorContainer,
              borderRadius: BorderRadius.circular(12),
            ),
            child: Text(
              state.errorMessage!,
              style: TextStyle(color: theme.colorScheme.onErrorContainer),
            ),
          ),
          const SizedBox(height: 12),
        ],
        Row(
          children: [
            Expanded(
              child: DropdownButtonFormField<int>(
                initialValue: state.year,
                decoration: InputDecoration(labelText: l10n.yearLabel),
                items: List.generate(
                  5,
                  (i) => DateTime.now().year - 2 + i,
                )
                    .map((y) => DropdownMenuItem(value: y, child: Text('$y')))
                    .toList(),
                onChanged: (y) {
                  if (y != null) notifier.selectPeriod(y, state.month, l10n);
                },
              ),
            ),
            const SizedBox(width: 12),
            Expanded(
              child: DropdownButtonFormField<int>(
                initialValue: state.month,
                decoration: InputDecoration(labelText: l10n.monthLabel),
                items: List.generate(12, (i) => i + 1)
                    .map((m) => DropdownMenuItem(
                        value: m, child: Text(m.toString().padLeft(2, '0'))))
                    .toList(),
                onChanged: (m) {
                  if (m != null) notifier.selectPeriod(state.year, m, l10n);
                },
              ),
            ),
          ],
        ),
        const SizedBox(height: 12),
        Wrap(
          spacing: 8,
          runSpacing: 8,
          children: [
            if (!isLocked)
              FilledButton.icon(
                onPressed:
                    state.isActionBusy ? null : () => notifier.generateDraft(l10n),
                icon: const Icon(Icons.calculate_outlined),
                label: Text(l10n.generateDraftButton),
              ),
            if (run != null && !isLocked)
              FilledButton.tonalIcon(
                onPressed: state.isActionBusy
                    ? null
                    : () => _confirmLock(context, ref, l10n),
                icon: const Icon(Icons.lock_outline),
                label: Text(l10n.lockMonthButton),
              ),
            if (run != null)
              OutlinedButton.icon(
                onPressed: () => _exportExcel(context, ref, l10n),
                icon: const Icon(Icons.download_outlined),
                label: Text(l10n.exportPayrollButton),
              ),
          ],
        ),
        const SizedBox(height: 16),
        if (run == null)
          Card(
            child: Padding(
              padding: const EdgeInsets.all(24),
              child: Center(child: Text(l10n.noPayrollRunYet)),
            ),
          )
        else ...[
          Row(
            children: [
              Chip(
                avatar: Icon(
                  isLocked ? Icons.lock : Icons.edit_note,
                  size: 16,
                ),
                label: Text(isLocked ? l10n.lockedBadge : l10n.draftBadge),
              ),
              const SizedBox(width: 12),
              Text(
                '${run.year}-${run.month.toString().padLeft(2, '0')}',
                style: theme.textTheme.titleMedium?.copyWith(
                  fontWeight: FontWeight.bold,
                ),
              ),
            ],
          ),
          const SizedBox(height: 10),
          ...run.items.map((item) => Card(
                margin: const EdgeInsets.only(bottom: 10),
                child: Padding(
                  padding: const EdgeInsets.all(14),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Row(
                        children: [
                          Expanded(
                            child: Text(
                              item.employeeName,
                              style: theme.textTheme.titleMedium?.copyWith(
                                fontWeight: FontWeight.bold,
                              ),
                            ),
                          ),
                          Text(
                            '${item.netSalary.toStringAsFixed(2)} ${item.currency}',
                            style: theme.textTheme.titleMedium?.copyWith(
                              color: theme.colorScheme.primary,
                              fontWeight: FontWeight.bold,
                            ),
                          ),
                        ],
                      ),
                      const SizedBox(height: 6),
                      Text(
                        '${l10n.baseSalaryLabel}: ${item.baseSalary.toStringAsFixed(2)} · '
                        '${l10n.lateDeductionLabel}: -${item.lateDeduction.toStringAsFixed(2)} · '
                        '${l10n.absenceDeductionLabel}: -${item.absenceDeduction.toStringAsFixed(2)} · '
                        '${l10n.overtimeAmountLabel}: +${item.overtimeAmount.toStringAsFixed(2)}',
                        style: theme.textTheme.bodySmall,
                      ),
                      if (item.manualBonus > 0 || item.manualDeduction > 0) ...[
                        const SizedBox(height: 4),
                        Text(
                          '+${item.manualBonus.toStringAsFixed(2)} / -${item.manualDeduction.toStringAsFixed(2)} (${item.manualAdjustmentReason ?? ''})',
                          style: theme.textTheme.bodySmall?.copyWith(
                            color: theme.colorScheme.secondary,
                          ),
                        ),
                      ],
                      if (!isLocked) ...[
                        const SizedBox(height: 8),
                        Align(
                          alignment: AlignmentDirectional.centerEnd,
                          child: TextButton.icon(
                            onPressed: state.isActionBusy
                                ? null
                                : () => showDialog<void>(
                                      context: context,
                                      builder: (_) => _AdjustmentDialog(item: item),
                                    ),
                            icon: const Icon(Icons.tune, size: 18),
                            label: Text(l10n.adjustBonusDeductionButton),
                          ),
                        ),
                      ],
                    ],
                  ),
                ),
              )),
        ],
      ],
    );
  }

  Future<void> _confirmLock(
    BuildContext context,
    WidgetRef ref,
    AppLocalizations l10n,
  ) async {
    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(l10n.lockMonthButton),
        content: Text(l10n.lockMonthConfirm),
        actions: [
          TextButton(
            onPressed: () => Navigator.of(ctx).pop(false),
            child: Text(l10n.cancelLabel),
          ),
          FilledButton(
            onPressed: () => Navigator.of(ctx).pop(true),
            child: Text(l10n.lockMonthButton),
          ),
        ],
      ),
    );
    if (ok == true) {
      await ref.read(adminPayrollControllerProvider.notifier).lockRun(l10n);
    }
  }

  Future<void> _exportExcel(
    BuildContext context,
    WidgetRef ref,
    AppLocalizations l10n,
  ) async {
    try {
      final state = ref.read(adminPayrollControllerProvider);
      final bytes = await ref
          .read(adminPayrollControllerProvider.notifier)
          .exportExcel();
      final dir = await getTemporaryDirectory();
      final file = File(
        '${dir.path}/hader-payroll-${state.year}-${state.month.toString().padLeft(2, '0')}.xlsx',
      );
      await file.writeAsBytes(bytes, flush: true);
      await Share.shareXFiles([XFile(file.path)]);
    } on ApiException catch (e) {
      if (context.mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text(e.localizedMessage(l10n))),
        );
      }
    }
  }
}

class _SalariesTab extends ConsumerWidget {
  const _SalariesTab();

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final salaries = ref.watch(
      adminPayrollControllerProvider.select((s) => s.salaries),
    );

    return ListView.separated(
      padding: const EdgeInsets.all(16),
      itemCount: salaries.length,
      separatorBuilder: (_, _) => const SizedBox(height: 8),
      itemBuilder: (context, index) {
        final s = salaries[index];
        return Card(
          child: ListTile(
            title: Text(s.employeeName),
            subtitle: Text(
              '${s.employeeEmail}${s.effectiveFrom != null ? ' · ${s.effectiveFrom}' : ''}',
            ),
            trailing: Text(
              '${s.baseSalary.toStringAsFixed(2)} ${s.currency}',
              style: Theme.of(context).textTheme.titleMedium?.copyWith(
                    fontWeight: FontWeight.bold,
                  ),
            ),
            onTap: () => showDialog<void>(
              context: context,
              builder: (_) => _SalaryDialog(profile: s),
            ),
          ),
        );
      },
    );
  }
}

class _RulesTab extends ConsumerStatefulWidget {
  const _RulesTab();

  @override
  ConsumerState<_RulesTab> createState() => _RulesTabState();
}

class _RulesTabState extends ConsumerState<_RulesTab> {
  final _formKey = GlobalKey<FormState>();
  final _divisorCtrl = TextEditingController();
  final _hoursCtrl = TextEditingController();
  final _lateValCtrl = TextEditingController();
  final _absenceCtrl = TextEditingController();
  final _unpaidCtrl = TextEditingController();
  final _otThreshCtrl = TextEditingController();
  final _otMultCtrl = TextEditingController();
  LateDeductionMode _lateMode = LateDeductionMode.perMinuteProportional;
  bool _synced = false;

  @override
  void dispose() {
    _divisorCtrl.dispose();
    _hoursCtrl.dispose();
    _lateValCtrl.dispose();
    _absenceCtrl.dispose();
    _unpaidCtrl.dispose();
    _otThreshCtrl.dispose();
    _otMultCtrl.dispose();
    super.dispose();
  }

  void _syncFromRule(PayrollRule r) {
    if (_synced) return;
    _synced = true;
    _divisorCtrl.text = r.dailyDivisor.toString();
    _hoursCtrl.text = r.standardDailyHours.toString();
    _lateMode = r.lateDeductionMode;
    _lateValCtrl.text = r.lateDeductionValue.toString();
    _absenceCtrl.text = r.absenceDeductionFactor.toString();
    _unpaidCtrl.text = r.unpaidLeaveDeductionFactor.toString();
    _otThreshCtrl.text = r.overtimeThresholdMinutes.toString();
    _otMultCtrl.text = r.overtimeRateMultiplier.toString();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final state = ref.watch(adminPayrollControllerProvider);
    final rule = state.rules;
    if (rule != null) _syncFromRule(rule);

    return Form(
      key: _formKey,
      child: SingleChildScrollView(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
          if (state.feedbackMessage != null) ...[
            Container(
              padding: const EdgeInsets.all(12),
              decoration: BoxDecoration(
                color: Theme.of(context).colorScheme.primaryContainer,
                borderRadius: BorderRadius.circular(12),
              ),
              child: Text(state.feedbackMessage!),
            ),
            const SizedBox(height: 12),
          ],
          TextFormField(
            controller: _divisorCtrl,
            keyboardType: const TextInputType.numberWithOptions(decimal: true),
            decoration: InputDecoration(labelText: l10n.dailyDivisorLabel),
            validator: _positiveNumValidator(l10n),
          ),
          const SizedBox(height: 12),
          TextFormField(
            controller: _hoursCtrl,
            keyboardType: const TextInputType.numberWithOptions(decimal: true),
            decoration: InputDecoration(labelText: l10n.standardDailyHoursLabel),
            validator: _positiveNumValidator(l10n),
          ),
          const SizedBox(height: 12),
          DropdownButtonFormField<LateDeductionMode>(
            initialValue: _lateMode,
            decoration: InputDecoration(labelText: l10n.lateDeductionModeLabel),
            items: [
              DropdownMenuItem(
                value: LateDeductionMode.none,
                child: Text(l10n.lateModeNone),
              ),
              DropdownMenuItem(
                value: LateDeductionMode.perMinuteProportional,
                child: Text(l10n.lateModeProportional),
              ),
              DropdownMenuItem(
                value: LateDeductionMode.fixedPerMinute,
                child: Text(l10n.lateModeFixed),
              ),
              DropdownMenuItem(
                value: LateDeductionMode.graceExcludedProportional,
                child: Text(l10n.lateModeGraceExcluded),
              ),
            ],
            onChanged: (v) {
              if (v != null) setState(() => _lateMode = v);
            },
          ),
          const SizedBox(height: 12),
          TextFormField(
            controller: _lateValCtrl,
            keyboardType: const TextInputType.numberWithOptions(decimal: true),
            decoration: InputDecoration(labelText: l10n.lateDeductionValueLabel),
            validator: _nonNegNumValidator(l10n),
          ),
          const SizedBox(height: 12),
          TextFormField(
            controller: _absenceCtrl,
            keyboardType: const TextInputType.numberWithOptions(decimal: true),
            decoration: InputDecoration(labelText: l10n.absenceFactorLabel),
            validator: _nonNegNumValidator(l10n),
          ),
          const SizedBox(height: 12),
          TextFormField(
            controller: _unpaidCtrl,
            keyboardType: const TextInputType.numberWithOptions(decimal: true),
            decoration: InputDecoration(labelText: l10n.unpaidLeaveFactorLabel),
            validator: _nonNegNumValidator(l10n),
          ),
          const SizedBox(height: 12),
          TextFormField(
            controller: _otThreshCtrl,
            keyboardType: TextInputType.number,
            decoration: InputDecoration(labelText: l10n.overtimeThresholdLabel),
            validator: _nonNegNumValidator(l10n),
          ),
          const SizedBox(height: 12),
          TextFormField(
            controller: _otMultCtrl,
            keyboardType: const TextInputType.numberWithOptions(decimal: true),
            decoration: InputDecoration(labelText: l10n.overtimeMultiplierLabel),
            validator: _nonNegNumValidator(l10n),
          ),
          const SizedBox(height: 20),
          FilledButton(
            onPressed: state.isActionBusy
                ? null
                : () async {
                    if (!_formKey.currentState!.validate()) return;
                    final updated = PayrollRule(
                      dailyDivisor: double.parse(_divisorCtrl.text),
                      standardDailyHours: double.parse(_hoursCtrl.text),
                      lateDeductionMode: _lateMode,
                      lateDeductionValue: double.parse(_lateValCtrl.text),
                      absenceDeductionFactor: double.parse(_absenceCtrl.text),
                      unpaidLeaveDeductionFactor: double.parse(_unpaidCtrl.text),
                      overtimeThresholdMinutes: int.parse(_otThreshCtrl.text),
                      overtimeRateMultiplier: double.parse(_otMultCtrl.text),
                      updatedAtUtc: DateTime.now().toUtc(),
                    );
                    await ref
                        .read(adminPayrollControllerProvider.notifier)
                        .updateRules(updated, l10n);
                  },
            child: Text(l10n.saveRulesButton),
          ),
          ],
        ),
      ),
    );
  }

  String? Function(String?) _positiveNumValidator(AppLocalizations l10n) => (v) {
        final d = double.tryParse((v ?? '').trim());
        return (d == null || d <= 0) ? l10n.validationRequired : null;
      };

  String? Function(String?) _nonNegNumValidator(AppLocalizations l10n) => (v) {
        final d = double.tryParse((v ?? '').trim());
        return (d == null || d < 0) ? l10n.validationRequired : null;
      };
}

class _SalaryDialog extends ConsumerStatefulWidget {
  final SalaryProfileItem profile;

  const _SalaryDialog({required this.profile});

  @override
  ConsumerState<_SalaryDialog> createState() => _SalaryDialogState();
}

class _SalaryDialogState extends ConsumerState<_SalaryDialog> {
  final _formKey = GlobalKey<FormState>();
  late final TextEditingController _salaryCtrl;
  late final TextEditingController _currencyCtrl;
  late String _effectiveFrom;

  @override
  void initState() {
    super.initState();
    _salaryCtrl = TextEditingController(
      text: widget.profile.baseSalary.toStringAsFixed(2),
    );
    _currencyCtrl = TextEditingController(text: widget.profile.currency);
    _effectiveFrom = widget.profile.effectiveFrom ??
        DateFormat('yyyy-MM-dd').format(DateTime.now());
  }

  @override
  void dispose() {
    _salaryCtrl.dispose();
    _currencyCtrl.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    return AlertDialog(
      title: Text('${l10n.editSalaryTitle}: ${widget.profile.employeeName}'),
      content: Form(
        key: _formKey,
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            TextFormField(
              controller: _salaryCtrl,
              keyboardType: const TextInputType.numberWithOptions(decimal: true),
              decoration: InputDecoration(labelText: l10n.baseSalaryLabel),
              validator: (v) {
                final d = double.tryParse((v ?? '').trim());
                return (d == null || d < 0) ? l10n.validationRequired : null;
              },
            ),
            const SizedBox(height: 12),
            TextFormField(
              controller: _currencyCtrl,
              decoration: InputDecoration(labelText: l10n.currencyLabel),
              validator: (v) => (v == null || v.trim().isEmpty)
                  ? l10n.validationRequired
                  : null,
            ),
            const SizedBox(height: 8),
            ListTile(
              contentPadding: EdgeInsets.zero,
              title: Text(l10n.effectiveFromLabel),
              subtitle: Text(_effectiveFrom),
              trailing: const Icon(Icons.calendar_today),
              onTap: () async {
                final picked = await showDatePicker(
                  context: context,
                  initialDate: DateTime.now(),
                  firstDate: DateTime(2020),
                  lastDate: DateTime(2035),
                );
                if (picked != null && mounted) {
                  setState(() {
                    _effectiveFrom = DateFormat('yyyy-MM-dd').format(picked);
                  });
                }
              },
            ),
          ],
        ),
      ),
      actions: [
        TextButton(
          onPressed: () => Navigator.of(context).pop(),
          child: Text(l10n.cancelLabel),
        ),
        FilledButton(
          onPressed: () async {
            if (!_formKey.currentState!.validate()) return;
            final ok = await ref
                .read(adminPayrollControllerProvider.notifier)
                .setSalary(
                  l10n: l10n,
                  userId: widget.profile.userId,
                  baseSalary: double.parse(_salaryCtrl.text.trim()),
                  currency: _currencyCtrl.text.trim(),
                  effectiveFrom: _effectiveFrom,
                );
            if (ok && mounted) {
              Navigator.of(context).pop();
            }
          },
          child: Text(l10n.saveButton),
        ),
      ],
    );
  }
}

class _AdjustmentDialog extends ConsumerStatefulWidget {
  final PayrollItem item;

  const _AdjustmentDialog({required this.item});

  @override
  ConsumerState<_AdjustmentDialog> createState() => _AdjustmentDialogState();
}

class _AdjustmentDialogState extends ConsumerState<_AdjustmentDialog> {
  final _formKey = GlobalKey<FormState>();
  late final TextEditingController _bonusCtrl;
  late final TextEditingController _deductionCtrl;
  late final TextEditingController _reasonCtrl;

  @override
  void initState() {
    super.initState();
    _bonusCtrl = TextEditingController(
      text: widget.item.manualBonus.toStringAsFixed(2),
    );
    _deductionCtrl = TextEditingController(
      text: widget.item.manualDeduction.toStringAsFixed(2),
    );
    _reasonCtrl = TextEditingController(
      text: widget.item.manualAdjustmentReason ?? '',
    );
  }

  @override
  void dispose() {
    _bonusCtrl.dispose();
    _deductionCtrl.dispose();
    _reasonCtrl.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    return AlertDialog(
      title: Text('${l10n.adjustBonusDeductionButton} - ${widget.item.employeeName}'),
      content: Form(
        key: _formKey,
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            TextFormField(
              controller: _bonusCtrl,
              keyboardType: const TextInputType.numberWithOptions(decimal: true),
              decoration: InputDecoration(labelText: l10n.manualBonusLabel),
              validator: (v) {
                final d = double.tryParse((v ?? '').trim());
                return (d == null || d < 0) ? l10n.validationRequired : null;
              },
            ),
            const SizedBox(height: 12),
            TextFormField(
              controller: _deductionCtrl,
              keyboardType: const TextInputType.numberWithOptions(decimal: true),
              decoration: InputDecoration(labelText: l10n.manualDeductionLabel),
              validator: (v) {
                final d = double.tryParse((v ?? '').trim());
                return (d == null || d < 0) ? l10n.validationRequired : null;
              },
            ),
            const SizedBox(height: 12),
            TextFormField(
              controller: _reasonCtrl,
              decoration: InputDecoration(labelText: l10n.adjustmentReasonLabel),
              validator: (v) {
                final b = double.tryParse(_bonusCtrl.text.trim()) ?? 0;
                final d = double.tryParse(_deductionCtrl.text.trim()) ?? 0;
                if ((b > 0 || d > 0) && (v == null || v.trim().length < 3)) {
                  return l10n.validationRequired;
                }
                return null;
              },
            ),
          ],
        ),
      ),
      actions: [
        TextButton(
          onPressed: () => Navigator.of(context).pop(),
          child: Text(l10n.cancelLabel),
        ),
        FilledButton(
          onPressed: () async {
            if (!_formKey.currentState!.validate()) return;
            final ok = await ref
                .read(adminPayrollControllerProvider.notifier)
                .adjustItem(
                  l10n: l10n,
                  itemId: widget.item.id,
                  manualBonus: double.parse(_bonusCtrl.text.trim()),
                  manualDeduction: double.parse(_deductionCtrl.text.trim()),
                  reason: _reasonCtrl.text,
                );
            if (ok && mounted) {
              Navigator.of(context).pop();
            }
          },
          child: Text(l10n.saveButton),
        ),
      ],
    );
  }
}

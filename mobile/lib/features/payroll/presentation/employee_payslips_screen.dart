import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:hader_mobile/features/payroll/data/payroll_models.dart';
import 'package:hader_mobile/features/payroll/presentation/payroll_controller.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';

class EmployeePayslipsScreen extends ConsumerStatefulWidget {
  const EmployeePayslipsScreen({super.key});

  @override
  ConsumerState<EmployeePayslipsScreen> createState() =>
      _EmployeePayslipsScreenState();
}

class _EmployeePayslipsScreenState
    extends ConsumerState<EmployeePayslipsScreen> {
  bool _initialized = false;

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    if (!_initialized) {
      _initialized = true;
      final l10n = AppLocalizations.of(context);
      Future.microtask(
        () => ref
            .read(employeePayslipControllerProvider.notifier)
            .loadPayslips(l10n),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final state = ref.watch(employeePayslipControllerProvider);
    final notifier = ref.read(employeePayslipControllerProvider.notifier);
    final theme = Theme.of(context);

    return Scaffold(
      appBar: AppBar(title: Text(l10n.myPayslipsTitle)),
      body: Builder(
        builder: (context) {
          if (state.isLoading && state.payslips.isEmpty) {
            return const Center(child: CircularProgressIndicator());
          }

          if (state.errorMessage != null && state.payslips.isEmpty) {
            return Center(
              child: Padding(
                padding: const EdgeInsets.all(24),
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Icon(
                      Icons.error_outline,
                      size: 48,
                      color: theme.colorScheme.error,
                    ),
                    const SizedBox(height: 12),
                    Text(
                      state.errorMessage!,
                      textAlign: TextAlign.center,
                      style: TextStyle(color: theme.colorScheme.error),
                    ),
                    const SizedBox(height: 12),
                    FilledButton.icon(
                      onPressed: () => notifier.loadPayslips(l10n),
                      icon: const Icon(Icons.refresh),
                      label: Text(l10n.retryCheck),
                    ),
                  ],
                ),
              ),
            );
          }

          if (state.payslips.isEmpty) {
            return Center(
              child: Padding(
                padding: const EdgeInsets.all(24),
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Icon(
                      Icons.receipt_long_outlined,
                      size: 56,
                      color: theme.colorScheme.outline,
                    ),
                    const SizedBox(height: 12),
                    Text(
                      l10n.noPayslipsFound,
                      textAlign: TextAlign.center,
                      style: theme.textTheme.titleMedium,
                    ),
                  ],
                ),
              ),
            );
          }

          return RefreshIndicator(
            onRefresh: () => notifier.loadPayslips(l10n),
            child: ListView.separated(
              padding: const EdgeInsets.all(16),
              itemCount: state.payslips.length,
              separatorBuilder: (_, _) => const SizedBox(height: 10),
              itemBuilder: (context, index) {
                final item = state.payslips[index];
                return _PayslipCard(item: item, l10n: l10n);
              },
            ),
          );
        },
      ),
    );
  }
}

class _PayslipCard extends StatelessWidget {
  final PayrollItem item;
  final AppLocalizations l10n;

  const _PayslipCard({required this.item, required this.l10n});

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final period = '${item.year}-${item.month.toString().padLeft(2, '0')}';

    return Card(
      child: ExpansionTile(
        leading: CircleAvatar(
          child: const Icon(Icons.payments_outlined),
        ),
        title: Text(
          period,
          style: theme.textTheme.titleMedium?.copyWith(
            fontWeight: FontWeight.bold,
          ),
        ),
        subtitle: Text(
          '${l10n.netSalaryLabel}: ${item.netSalary.toStringAsFixed(2)} ${item.currency}',
          style: TextStyle(
            color: theme.colorScheme.primary,
            fontWeight: FontWeight.w600,
          ),
        ),
        children: [
          Padding(
            padding: const EdgeInsets.fromLTRB(16, 0, 16, 16),
            child: Column(
              children: [
                _LineRow(l10n.baseSalaryLabel,
                    '${item.baseSalary.toStringAsFixed(2)} ${item.currency}'),
                _LineRow(l10n.overtimeAmountLabel,
                    '+${item.overtimeAmount.toStringAsFixed(2)} (${item.overtimeMinutes}m)'),
                if (item.manualBonus > 0)
                  _LineRow(l10n.manualBonusLabel,
                      '+${item.manualBonus.toStringAsFixed(2)}'),
                _LineRow(l10n.lateDeductionLabel,
                    '-${item.lateDeduction.toStringAsFixed(2)} (${item.effectiveLateMinutes}m)'),
                _LineRow(l10n.absenceDeductionLabel,
                    '-${item.absenceDeduction.toStringAsFixed(2)} (${item.absentDays}d)'),
                _LineRow(l10n.unpaidLeaveDeductionLabel,
                    '-${item.unpaidLeaveDeduction.toStringAsFixed(2)} (${item.unpaidLeaveDays}d)'),
                if (item.manualDeduction > 0)
                  _LineRow(l10n.manualDeductionLabel,
                      '-${item.manualDeduction.toStringAsFixed(2)}'),
                if (item.manualAdjustmentReason != null &&
                    item.manualAdjustmentReason!.isNotEmpty)
                  _LineRow(l10n.reasonLabel, item.manualAdjustmentReason!),
                const Divider(),
                _LineRow(
                  l10n.netSalaryLabel,
                  '${item.netSalary.toStringAsFixed(2)} ${item.currency}',
                  bold: true,
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

class _LineRow extends StatelessWidget {
  final String label;
  final String value;
  final bool bold;

  const _LineRow(this.label, this.value, {this.bold = false});

  @override
  Widget build(BuildContext context) {
    final style = bold
        ? const TextStyle(fontWeight: FontWeight.bold)
        : Theme.of(context).textTheme.bodyMedium;
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 3),
      child: Row(
        mainAxisAlignment: MainAxisAlignment.spaceBetween,
        children: [
          Flexible(child: Text(label, style: style)),
          const SizedBox(width: 8),
          Text(value, style: style),
        ],
      ),
    );
  }
}

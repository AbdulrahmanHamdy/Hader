import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:hader_mobile/core/time/company_time.dart';
import 'package:hader_mobile/features/corrections/presentation/employee_corrections_screen.dart';
import 'package:hader_mobile/features/employee/presentation/employee_controller.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';
import 'package:intl/intl.dart';

class EmployeeHistoryTab extends ConsumerWidget {
  const EmployeeHistoryTab({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final state = ref.watch(employeeControllerProvider);
    final notifier = ref.read(employeeControllerProvider.notifier);
    final theme = Theme.of(context);

    final summary = state.summary;

    return RefreshIndicator(
      onRefresh: () => notifier.refreshAll(l10n),
      child: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          Card(
            child: Padding(
              padding: const EdgeInsets.all(16),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Row(
                    mainAxisAlignment: MainAxisAlignment.spaceBetween,
                    children: [
                      Text(
                        l10n.monthlySummaryTitle,
                        style: theme.textTheme.titleMedium?.copyWith(
                          fontWeight: FontWeight.bold,
                        ),
                      ),
                      Row(
                        children: [
                          IconButton(
                            onPressed: () {
                              final prev = DateTime(
                                state.selectedYear,
                                state.selectedMonth - 1,
                              );
                              notifier.changeSummaryMonth(
                                prev.year,
                                prev.month,
                                l10n,
                              );
                            },
                            icon: const Icon(Icons.chevron_left),
                          ),
                          Text(
                            '${state.selectedYear}-${state.selectedMonth.toString().padLeft(2, '0')}',
                            style: theme.textTheme.titleSmall,
                          ),
                          IconButton(
                            onPressed: () {
                              final next = DateTime(
                                state.selectedYear,
                                state.selectedMonth + 1,
                              );
                              notifier.changeSummaryMonth(
                                next.year,
                                next.month,
                                l10n,
                              );
                            },
                            icon: const Icon(Icons.chevron_right),
                          ),
                        ],
                      ),
                    ],
                  ),
                  const SizedBox(height: 12),
                  if (summary != null)
                    Wrap(
                      spacing: 12,
                      runSpacing: 12,
                      children: [
                        _SummaryChip(
                          label: l10n.presentDaysLabel,
                          value: '${summary.presentDays}/${summary.expectedWorkingDays}',
                        ),
                        _SummaryChip(
                          label: l10n.absentDaysLabel,
                          value: '${summary.absentDays}',
                        ),
                        _SummaryChip(
                          label: l10n.totalLateLabel,
                          value: l10n.minutesShort(summary.lateMinutes),
                        ),
                        _SummaryChip(
                          label: l10n.totalWorkedLabel,
                          value: l10n.hoursMinutesFormat(
                            summary.workedMinutes ~/ 60,
                            summary.workedMinutes % 60,
                          ),
                        ),
                        _SummaryChip(
                          label: l10n.missingCheckOutDaysLabel,
                          value: '${summary.missingCheckOutDays}',
                        ),
                      ],
                    ),
                ],
              ),
            ),
          ),
          const SizedBox(height: 12),
          OutlinedButton.icon(
            onPressed: () => Navigator.of(context).push(
              MaterialPageRoute<void>(
                builder: (_) => const EmployeeCorrectionsScreen(),
              ),
            ),
            icon: const Icon(Icons.edit_calendar_outlined),
            label: Text(l10n.correctionRequestsTitle),
          ),
          const SizedBox(height: 16),
          Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              Text(
                l10n.attendanceHistoryTitle,
                style: theme.textTheme.titleMedium?.copyWith(
                  fontWeight: FontWeight.bold,
                ),
              ),
              Row(
                children: [
                  if (state.filterFrom != null)
                    TextButton(
                      onPressed: () =>
                          notifier.applyDateFilter(null, null, l10n),
                      child: Text(l10n.clearFilter),
                    ),
                  OutlinedButton.icon(
                    onPressed: () => _pickDateRange(context, notifier, l10n),
                    icon: const Icon(Icons.date_range, size: 18),
                    label: Text(l10n.filterDateRange),
                  ),
                ],
              ),
            ],
          ),
          const SizedBox(height: 8),
          if (state.history.isEmpty)
            Padding(
              padding: const EdgeInsets.symmetric(vertical: 32),
              child: Text(
                l10n.noRecordsFound,
                textAlign: TextAlign.center,
                style: theme.textTheme.bodyMedium?.copyWith(
                  color: theme.colorScheme.onSurfaceVariant,
                ),
              ),
            )
          else
            ...state.history.map((record) {
              final tzId = state.status?.timeZoneId;
              final inStr = record.checkInUtc != null
                  ? CompanyTime.formatTime(record.checkInUtc!, timeZoneId: tzId)
                  : '--:--';
              final outStr = record.checkOutUtc != null
                  ? CompanyTime.formatTime(record.checkOutUtc!, timeZoneId: tzId)
                  : '--:--';
              final worked = record.workedMinutes != null
                  ? l10n.hoursMinutesFormat(
                      record.workedMinutes! ~/ 60,
                      record.workedMinutes! % 60,
                    )
                  : '--';

              return Card(
                margin: const EdgeInsets.only(bottom: 10),
                child: ListTile(
                  title: Text(
                    record.workDate,
                    style: const TextStyle(fontWeight: FontWeight.w600),
                  ),
                  subtitle: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        '${l10n.checkedInLabel}: $inStr  •  ${l10n.checkedOutLabel}: $outStr',
                      ),
                      Text(
                        '${l10n.lateLabel}: ${l10n.minutesShort(record.lateMinutes)}  •  ${l10n.workedLabel}: $worked',
                      ),
                      if (record.isManuallyEdited || record.isMissingCheckOut)
                        Padding(
                          padding: const EdgeInsets.only(top: 6),
                          child: Wrap(
                            spacing: 6,
                            children: [
                              if (record.isManuallyEdited)
                                Chip(
                                  visualDensity: VisualDensity.compact,
                                  label: Text(l10n.manuallyEditedBadge),
                                ),
                              if (record.isMissingCheckOut)
                                Chip(
                                  visualDensity: VisualDensity.compact,
                                  backgroundColor:
                                      theme.colorScheme.errorContainer,
                                  label: Text(l10n.missingCheckOutBadge),
                                ),
                            ],
                          ),
                        ),
                    ],
                  ),
                ),
              );
            }),
          if (state.historyPage < state.historyTotalPages)
            Padding(
              padding: const EdgeInsets.symmetric(vertical: 8),
              child: OutlinedButton(
                onPressed: state.isHistoryLoading
                    ? null
                    : () => notifier.loadMoreHistory(l10n),
                child: state.isHistoryLoading
                    ? const SizedBox(
                        width: 18,
                        height: 18,
                        child: CircularProgressIndicator(strokeWidth: 2),
                      )
                    : Text(l10n.loadMoreButton),
              ),
            ),
        ],
      ),
    );
  }

  Future<void> _pickDateRange(
    BuildContext context,
    EmployeeController notifier,
    AppLocalizations l10n,
  ) async {
    final now = DateTime.now();
    final picked = await showDateRangePicker(
      context: context,
      firstDate: DateTime(2024, 1, 1),
      lastDate: DateTime(now.year + 1, 12, 31),
    );
    if (picked == null) return;
    final fmt = DateFormat('yyyy-MM-dd');
    await notifier.applyDateFilter(
      fmt.format(picked.start),
      fmt.format(picked.end),
      l10n,
    );
  }
}

class _SummaryChip extends StatelessWidget {
  final String label;
  final String value;

  const _SummaryChip({required this.label, required this.value});

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
      decoration: BoxDecoration(
        color: theme.colorScheme.surfaceContainerHighest.withValues(alpha: 0.6),
        borderRadius: BorderRadius.circular(10),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(label, style: theme.textTheme.labelSmall),
          Text(
            value,
            style: theme.textTheme.titleSmall?.copyWith(
              fontWeight: FontWeight.bold,
            ),
          ),
        ],
      ),
    );
  }
}

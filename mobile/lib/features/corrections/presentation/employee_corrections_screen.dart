import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:hader_mobile/core/time/company_time.dart';
import 'package:hader_mobile/features/corrections/data/correction_models.dart';
import 'package:hader_mobile/features/corrections/presentation/correction_controller.dart';
import 'package:hader_mobile/features/leave/data/leave_models.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';
import 'package:intl/intl.dart';

class EmployeeCorrectionsScreen extends ConsumerStatefulWidget {
  const EmployeeCorrectionsScreen({super.key});

  @override
  ConsumerState<EmployeeCorrectionsScreen> createState() =>
      _EmployeeCorrectionsScreenState();
}

class _EmployeeCorrectionsScreenState
    extends ConsumerState<EmployeeCorrectionsScreen> {
  bool _loaded = false;

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    if (!_loaded) {
      _loaded = true;
      final l10n = AppLocalizations.of(context);
      Future.microtask(
        () => ref
            .read(employeeCorrectionControllerProvider.notifier)
            .loadAll(l10n),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final state = ref.watch(employeeCorrectionControllerProvider);
    final notifier = ref.read(employeeCorrectionControllerProvider.notifier);
    final theme = Theme.of(context);

    return Scaffold(
      appBar: AppBar(title: Text(l10n.correctionRequestsTitle)),
      floatingActionButton: FloatingActionButton.extended(
        onPressed:
            state.isBusy ? null : () => _openCreateDialog(context, l10n),
        icon: const Icon(Icons.edit_calendar_outlined),
        label: Text(l10n.newCorrectionButton),
      ),
      body: RefreshIndicator(
        onRefresh: () => notifier.loadAll(l10n),
        child: _buildBody(context, state, notifier, l10n, theme),
      ),
    );
  }

  Widget _buildBody(
    BuildContext context,
    EmployeeCorrectionState state,
    EmployeeCorrectionController notifier,
    AppLocalizations l10n,
    ThemeData theme,
  ) {
    if (state.isLoading && state.items.isEmpty) {
      return const Center(child: CircularProgressIndicator());
    }

    if (state.errorMessage != null && state.items.isEmpty) {
      return ListView(
        padding: const EdgeInsets.all(24),
        children: [
          Center(
            child: Column(
              children: [
                Icon(Icons.error_outline,
                    size: 48, color: theme.colorScheme.error),
                const SizedBox(height: 12),
                Text(state.errorMessage!, textAlign: TextAlign.center),
                const SizedBox(height: 12),
                FilledButton(
                  onPressed: () => notifier.loadAll(l10n),
                  child: Text(l10n.retryCheck),
                ),
              ],
            ),
          ),
        ],
      );
    }

    if (state.items.isEmpty) {
      return ListView(
        padding: const EdgeInsets.all(32),
        children: [
          Icon(Icons.fact_check_outlined,
              size: 48, color: theme.colorScheme.onSurfaceVariant),
          const SizedBox(height: 12),
          Text(
            l10n.noCorrectionsFound,
            textAlign: TextAlign.center,
            style: theme.textTheme.bodyMedium?.copyWith(
              color: theme.colorScheme.onSurfaceVariant,
            ),
          ),
        ],
      );
    }

    return ListView.builder(
      padding: const EdgeInsets.fromLTRB(16, 16, 16, 88),
      itemCount: state.items.length,
      itemBuilder: (ctx, idx) {
        final item = state.items[idx];
        return _CorrectionCard(
          item: item,
          l10n: l10n,
          onCancel: item.status == RequestStatus.pending
              ? () => notifier.cancel(item.id, l10n)
              : null,
        );
      },
    );
  }

  Future<void> _openCreateDialog(
    BuildContext context,
    AppLocalizations l10n,
  ) async {
    final formKey = GlobalKey<FormState>();
    final reasonCtrl = TextEditingController();
    var workDate = DateTime.now();
    TimeOfDay? proposedIn;
    TimeOfDay? proposedOut;
    String? timeError;

    await showDialog<void>(
      context: context,
      builder: (ctx) => StatefulBuilder(
        builder: (ctx, setLocal) => AlertDialog(
          title: Text(l10n.newCorrectionButton),
          content: SingleChildScrollView(
            child: Form(
              key: formKey,
              child: Column(
                mainAxisSize: MainAxisSize.min,
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  OutlinedButton.icon(
                    onPressed: () async {
                      final now = DateTime.now();
                      final picked = await showDatePicker(
                        context: ctx,
                        initialDate: workDate,
                        firstDate: now.subtract(const Duration(days: 90)),
                        lastDate: now,
                      );
                      if (picked != null) {
                        setLocal(() => workDate = picked);
                      }
                    },
                    icon: const Icon(Icons.calendar_today, size: 16),
                    label: Text(DateFormat('yyyy-MM-dd').format(workDate)),
                  ),
                  const SizedBox(height: 10),
                  OutlinedButton.icon(
                    onPressed: () async {
                      final t = await showTimePicker(
                        context: ctx,
                        initialTime:
                            proposedIn ?? const TimeOfDay(hour: 9, minute: 0),
                      );
                      if (t != null) {
                        setLocal(() {
                          proposedIn = t;
                          timeError = null;
                        });
                      }
                    },
                    icon: const Icon(Icons.login, size: 16),
                    label: Text(
                      proposedIn != null
                          ? '${l10n.checkedInLabel}: ${proposedIn!.format(ctx)}'
                          : l10n.pickCheckInTime,
                    ),
                  ),
                  const SizedBox(height: 8),
                  OutlinedButton.icon(
                    onPressed: () async {
                      final t = await showTimePicker(
                        context: ctx,
                        initialTime:
                            proposedOut ?? const TimeOfDay(hour: 17, minute: 0),
                      );
                      if (t != null) {
                        setLocal(() {
                          proposedOut = t;
                          timeError = null;
                        });
                      }
                    },
                    icon: const Icon(Icons.logout, size: 16),
                    label: Text(
                      proposedOut != null
                          ? '${l10n.checkedOutLabel}: ${proposedOut!.format(ctx)}'
                          : l10n.pickCheckOutTime,
                    ),
                  ),
                  if (timeError != null) ...[
                    const SizedBox(height: 6),
                    Text(
                      timeError!,
                      style: TextStyle(color: Theme.of(ctx).colorScheme.error),
                    ),
                  ],
                  const SizedBox(height: 10),
                  TextFormField(
                    controller: reasonCtrl,
                    maxLines: 3,
                    decoration: InputDecoration(labelText: l10n.reasonLabel),
                    validator: (v) => (v == null || v.trim().length < 5)
                        ? l10n.manualEditReasonMin
                        : null,
                  ),
                ],
              ),
            ),
          ),
          actions: [
            TextButton(
              onPressed: () => Navigator.of(ctx).pop(),
              child: Text(l10n.cancelLabel),
            ),
            FilledButton(
              onPressed: () async {
                if (proposedIn == null && proposedOut == null) {
                  setLocal(() => timeError = l10n.selectAtLeastOneTime);
                  return;
                }
                if (!formKey.currentState!.validate()) return;

                DateTime? toUtc(TimeOfDay? t) => t == null
                    ? null
                    : CompanyTime.wallClockToUtc(
                        year: workDate.year,
                        month: workDate.month,
                        day: workDate.day,
                        hour: t.hour,
                        minute: t.minute,
                      );

                final ok = await ref
                    .read(employeeCorrectionControllerProvider.notifier)
                    .submit(
                      workDate: DateFormat('yyyy-MM-dd').format(workDate),
                      proposedCheckInUtc: toUtc(proposedIn),
                      proposedCheckOutUtc: toUtc(proposedOut),
                      reason: reasonCtrl.text,
                      l10n: l10n,
                    );
                if (ok && ctx.mounted) Navigator.of(ctx).pop();
              },
              child: Text(l10n.saveButton),
            ),
          ],
        ),
      ),
    );
  }
}

class _CorrectionCard extends StatelessWidget {
  final CorrectionRequestItem item;
  final AppLocalizations l10n;
  final VoidCallback? onCancel;

  const _CorrectionCard({
    required this.item,
    required this.l10n,
    this.onCancel,
  });

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    String fmtTime(DateTime? utc) =>
        utc != null ? CompanyTime.formatTime(utc) : '--:--';

    return Card(
      margin: const EdgeInsets.only(bottom: 10),
      child: Padding(
        padding: const EdgeInsets.all(14),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              mainAxisAlignment: MainAxisAlignment.spaceBetween,
              children: [
                Text(
                  item.workDate,
                  style: const TextStyle(fontWeight: FontWeight.bold),
                ),
                Chip(
                  visualDensity: VisualDensity.compact,
                  label: Text(item.status.label(l10n)),
                ),
              ],
            ),
            const SizedBox(height: 6),
            Row(
              children: [
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        l10n.originalTimesLabel,
                        style: theme.textTheme.labelSmall,
                      ),
                      Text(
                        '${fmtTime(item.originalCheckInUtc)} → ${fmtTime(item.originalCheckOutUtc)}',
                      ),
                    ],
                  ),
                ),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        l10n.proposedTimesLabel,
                        style: theme.textTheme.labelSmall,
                      ),
                      Text(
                        '${fmtTime(item.proposedCheckInUtc)} → ${fmtTime(item.proposedCheckOutUtc)}',
                        style: TextStyle(
                          fontWeight: FontWeight.w600,
                          color: theme.colorScheme.primary,
                        ),
                      ),
                    ],
                  ),
                ),
              ],
            ),
            const SizedBox(height: 8),
            Text(item.reason),
            if (item.rejectionReason != null &&
                item.rejectionReason!.isNotEmpty)
              Padding(
                padding: const EdgeInsets.only(top: 6),
                child: Text(
                  '${l10n.rejectionReasonLabel}: ${item.rejectionReason}',
                  style: TextStyle(color: theme.colorScheme.error),
                ),
              ),
            if (onCancel != null)
              Align(
                alignment: AlignmentDirectional.centerEnd,
                child: TextButton(
                  onPressed: onCancel,
                  child: Text(l10n.cancelRequestButton),
                ),
              ),
          ],
        ),
      ),
    );
  }
}

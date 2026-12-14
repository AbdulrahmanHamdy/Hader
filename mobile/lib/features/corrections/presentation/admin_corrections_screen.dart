import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:hader_mobile/features/corrections/data/correction_models.dart';
import 'package:hader_mobile/features/corrections/presentation/correction_controller.dart';
import 'package:hader_mobile/features/leave/data/leave_models.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';
import 'package:intl/intl.dart';

class AdminCorrectionsScreen extends ConsumerStatefulWidget {
  const AdminCorrectionsScreen({super.key});

  @override
  ConsumerState<AdminCorrectionsScreen> createState() =>
      _AdminCorrectionsScreenState();
}

class _AdminCorrectionsScreenState
    extends ConsumerState<AdminCorrectionsScreen> {
  bool _loaded = false;

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    if (!_loaded) {
      _loaded = true;
      final l10n = AppLocalizations.of(context);
      Future.microtask(
        () => ref.read(adminCorrectionControllerProvider.notifier).loadAll(l10n),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final state = ref.watch(adminCorrectionControllerProvider);
    final notifier = ref.read(adminCorrectionControllerProvider.notifier);
    final theme = Theme.of(context);

    return Scaffold(
      appBar: AppBar(title: Text(l10n.correctionRequestsTitle)),
      body: Column(
        children: [
          SingleChildScrollView(
            scrollDirection: Axis.horizontal,
            padding: const EdgeInsets.fromLTRB(16, 10, 16, 6),
            child: Row(
              children: [
                FilterChip(
                  label: Text(l10n.allFilter),
                  selected: state.statusFilter == null,
                  onSelected: (_) => notifier.setStatusFilter(null, l10n),
                ),
                const SizedBox(width: 8),
                ...RequestStatus.values.map(
                  (s) => Padding(
                    padding: const EdgeInsetsDirectional.only(end: 8),
                    child: FilterChip(
                      label: Text(s.label(l10n)),
                      selected: state.statusFilter == s,
                      onSelected: (_) => notifier.setStatusFilter(s, l10n),
                    ),
                  ),
                ),
              ],
            ),
          ),
          if (state.errorMessage != null)
            Padding(
              padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 6),
              child: Text(
                state.errorMessage!,
                style: TextStyle(color: theme.colorScheme.error),
              ),
            ),
          Expanded(
            child: state.isLoading && state.items.isEmpty
                ? const Center(child: CircularProgressIndicator())
                : RefreshIndicator(
                    onRefresh: () => notifier.loadAll(l10n),
                    child: state.items.isEmpty
                        ? ListView(
                            children: [
                              Padding(
                                padding: const EdgeInsets.all(32),
                                child: Text(
                                  l10n.noCorrectionsFound,
                                  textAlign: TextAlign.center,
                                ),
                              ),
                            ],
                          )
                        : ListView.builder(
                            padding: const EdgeInsets.all(16),
                            itemCount: state.items.length,
                            itemBuilder: (ctx, idx) => _AdminCorrectionCard(
                              item: state.items[idx],
                              l10n: l10n,
                              isBusy: state.isBusy,
                              onApprove: () =>
                                  notifier.approve(state.items[idx].id, l10n),
                              onReject: () => _rejectDialog(
                                context,
                                state.items[idx],
                                notifier,
                                l10n,
                              ),
                            ),
                          ),
                  ),
          ),
        ],
      ),
    );
  }

  Future<void> _rejectDialog(
    BuildContext context,
    CorrectionRequestItem item,
    AdminCorrectionController notifier,
    AppLocalizations l10n,
  ) async {
    final formKey = GlobalKey<FormState>();
    final reasonCtrl = TextEditingController();

    await showDialog<void>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(l10n.rejectButton),
        content: Form(
          key: formKey,
          child: TextFormField(
            controller: reasonCtrl,
            maxLines: 3,
            decoration: InputDecoration(labelText: l10n.rejectionReasonLabel),
            validator: (v) => (v == null || v.trim().length < 3)
                ? l10n.validationRequired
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
              final ok = await notifier.reject(item.id, reasonCtrl.text, l10n);
              if (ok && ctx.mounted) Navigator.of(ctx).pop();
            },
            child: Text(l10n.rejectButton),
          ),
        ],
      ),
    );
  }
}

class _AdminCorrectionCard extends StatelessWidget {
  final CorrectionRequestItem item;
  final AppLocalizations l10n;
  final bool isBusy;
  final VoidCallback onApprove;
  final VoidCallback onReject;

  const _AdminCorrectionCard({
    required this.item,
    required this.l10n,
    required this.isBusy,
    required this.onApprove,
    required this.onReject,
  });

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    String fmt(DateTime? utc) =>
        utc != null ? DateFormat.Hm().format(utc.toLocal()) : '--:--';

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
                Expanded(
                  child: Text(
                    '${item.employeeName} • ${item.workDate}',
                    style: const TextStyle(fontWeight: FontWeight.bold),
                  ),
                ),
                Chip(
                  visualDensity: VisualDensity.compact,
                  label: Text(item.status.label(l10n)),
                ),
              ],
            ),
            const SizedBox(height: 8),
            Container(
              padding: const EdgeInsets.all(10),
              decoration: BoxDecoration(
                color: theme.colorScheme.surfaceContainerHighest
                    .withValues(alpha: 0.5),
                borderRadius: BorderRadius.circular(10),
              ),
              child: Row(
                children: [
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(l10n.originalTimesLabel,
                            style: theme.textTheme.labelSmall),
                        Text(
                            '${l10n.checkedInLabel}: ${fmt(item.originalCheckInUtc)}'),
                        Text(
                            '${l10n.checkedOutLabel}: ${fmt(item.originalCheckOutUtc)}'),
                      ],
                    ),
                  ),
                  const Icon(Icons.arrow_forward, size: 18),
                  const SizedBox(width: 8),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(l10n.proposedTimesLabel,
                            style: theme.textTheme.labelSmall),
                        Text(
                          '${l10n.checkedInLabel}: ${fmt(item.proposedCheckInUtc)}',
                          style: TextStyle(color: theme.colorScheme.primary),
                        ),
                        Text(
                          '${l10n.checkedOutLabel}: ${fmt(item.proposedCheckOutUtc)}',
                          style: TextStyle(color: theme.colorScheme.primary),
                        ),
                      ],
                    ),
                  ),
                ],
              ),
            ),
            const SizedBox(height: 8),
            Text(item.reason),
            if (item.status == RequestStatus.pending)
              Row(
                mainAxisAlignment: MainAxisAlignment.end,
                children: [
                  TextButton(
                    onPressed: isBusy ? null : onReject,
                    child: Text(l10n.rejectButton),
                  ),
                  const SizedBox(width: 8),
                  FilledButton(
                    onPressed: isBusy ? null : onApprove,
                    child: Text(l10n.approveButton),
                  ),
                ],
              ),
          ],
        ),
      ),
    );
  }
}

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:hader_mobile/core/time/company_time.dart';
import 'package:hader_mobile/features/corrections/data/correction_models.dart';
import 'package:hader_mobile/features/corrections/presentation/correction_controller.dart';
import 'package:hader_mobile/features/leave/data/leave_models.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';

class AdminCorrectionsScreen extends ConsumerStatefulWidget {
  final bool embedded;

  const AdminCorrectionsScreen({super.key, this.embedded = false});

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

    final body = Column(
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
                            onApprove: () async {
                              await notifier.approve(state.items[idx].id, l10n);
                              if (!context.mounted) return;
                              final err = ref
                                  .read(adminCorrectionControllerProvider)
                                  .errorMessage;
                              ScaffoldMessenger.of(context).showSnackBar(
                                SnackBar(
                                  content: Text(err ?? l10n.requestApprovedMsg),
                                ),
                              );
                            },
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
    );

    if (widget.embedded) {
      return body;
    }

    return Scaffold(
      appBar: AppBar(title: Text(l10n.correctionRequestsTitle)),
      body: body,
    );
  }

  Future<void> _rejectDialog(
    BuildContext context,
    CorrectionRequestItem item,
    AdminCorrectionController notifier,
    AppLocalizations l10n,
  ) async {
    final ok = await showDialog<bool>(
      context: context,
      builder: (_) =>
          _RejectCorrectionDialog(itemId: item.id, notifier: notifier),
    );
    if (ok == true && context.mounted) {
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text(l10n.requestRejectedMsg)),
      );
    }
  }
}

class _RejectCorrectionDialog extends StatefulWidget {
  final String itemId;
  final AdminCorrectionController notifier;

  const _RejectCorrectionDialog({
    required this.itemId,
    required this.notifier,
  });

  @override
  State<_RejectCorrectionDialog> createState() =>
      _RejectCorrectionDialogState();
}

class _RejectCorrectionDialogState extends State<_RejectCorrectionDialog> {
  final _formKey = GlobalKey<FormState>();
  final _reasonCtrl = TextEditingController();

  @override
  void dispose() {
    _reasonCtrl.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    return AlertDialog(
      title: Text(l10n.rejectButton),
      content: Form(
        key: _formKey,
        child: TextFormField(
          controller: _reasonCtrl,
          maxLines: 3,
          decoration: InputDecoration(labelText: l10n.rejectionReasonLabel),
          validator: (v) => (v == null || v.trim().length < 3)
              ? l10n.validationRequired
              : null,
        ),
      ),
      actions: [
        TextButton(
          onPressed: () => Navigator.of(context).pop(false),
          child: Text(l10n.cancelLabel),
        ),
        FilledButton(
          onPressed: () async {
            if (!_formKey.currentState!.validate()) return;
            final ok = await widget.notifier
                .reject(widget.itemId, _reasonCtrl.text, l10n);
            if (ok && mounted) Navigator.of(context).pop(true);
          },
          child: Text(l10n.rejectButton),
        ),
      ],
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
            if (item.status == RequestStatus.pending) ...[
              const SizedBox(height: 10),
              Align(
                alignment: AlignmentDirectional.centerEnd,
                child: Wrap(
                  spacing: 8,
                  runSpacing: 8,
                  children: [
                    OutlinedButton.icon(
                      onPressed: isBusy ? null : onReject,
                      icon: const Icon(Icons.close, size: 18),
                      label: Text(l10n.rejectButton),
                      style: OutlinedButton.styleFrom(
                        foregroundColor: theme.colorScheme.error,
                        side: BorderSide(color: theme.colorScheme.error),
                      ),
                    ),
                    FilledButton.icon(
                      onPressed: isBusy ? null : onApprove,
                      icon: const Icon(Icons.check, size: 18),
                      label: Text(l10n.approveButton),
                    ),
                  ],
                ),
              ),
            ],
          ],
        ),
      ),
    );
  }
}

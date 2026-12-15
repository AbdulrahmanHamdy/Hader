import 'dart:io';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:hader_mobile/core/network/api_exception.dart';
import 'package:hader_mobile/features/leave/data/leave_models.dart';
import 'package:hader_mobile/features/leave/presentation/leave_controller.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';
import 'package:path_provider/path_provider.dart';
import 'package:share_plus/share_plus.dart';

class AdminLeaveScreen extends ConsumerStatefulWidget {
  final bool embedded;

  const AdminLeaveScreen({super.key, this.embedded = false});

  @override
  ConsumerState<AdminLeaveScreen> createState() => _AdminLeaveScreenState();
}

class _AdminLeaveScreenState extends ConsumerState<AdminLeaveScreen>
    with SingleTickerProviderStateMixin {
  late final TabController _tabController;
  bool _loaded = false;

  @override
  void initState() {
    super.initState();
    _tabController = TabController(length: 2, vsync: this);
  }

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    if (!_loaded) {
      _loaded = true;
      final l10n = AppLocalizations.of(context);
      Future.microtask(
        () => ref.read(adminLeaveControllerProvider.notifier).loadAll(l10n),
      );
    }
  }

  @override
  void dispose() {
    _tabController.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final state = ref.watch(adminLeaveControllerProvider);
    final notifier = ref.read(adminLeaveControllerProvider.notifier);

    final tabBar = TabBar(
      controller: _tabController,
      tabs: [
        Tab(text: l10n.leaveRequestsTab),
        Tab(text: l10n.leaveBalancesTab),
      ],
    );

    final tabViews = TabBarView(
      controller: _tabController,
      children: [
        _buildRequestsTab(context, state, notifier, l10n),
        _buildBalancesTab(context, state, notifier, l10n),
      ],
    );

    if (widget.embedded) {
      return Column(
        children: [
          tabBar,
          Expanded(child: tabViews),
        ],
      );
    }

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.leaveManagementTitle),
        bottom: tabBar,
      ),
      body: tabViews,
    );
  }

  Widget _buildRequestsTab(
    BuildContext context,
    AdminLeaveState state,
    AdminLeaveController notifier,
    AppLocalizations l10n,
  ) {
    final theme = Theme.of(context);

    return Column(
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
          child: state.isLoading && state.requests.isEmpty
              ? const Center(child: CircularProgressIndicator())
              : RefreshIndicator(
                  onRefresh: () => notifier.loadAll(l10n),
                  child: state.requests.isEmpty
                      ? ListView(
                          children: [
                            Padding(
                              padding: const EdgeInsets.all(32),
                              child: Text(
                                l10n.noLeaveRequestsFound,
                                textAlign: TextAlign.center,
                              ),
                            ),
                          ],
                        )
                      : ListView.builder(
                          padding: const EdgeInsets.all(16),
                          itemCount: state.requests.length,
                          itemBuilder: (ctx, idx) {
                            final req = state.requests[idx];
                            return Card(
                              margin: const EdgeInsets.only(bottom: 10),
                              child: Padding(
                                padding: const EdgeInsets.all(14),
                                child: Column(
                                  crossAxisAlignment: CrossAxisAlignment.start,
                                  children: [
                                    Row(
                                      mainAxisAlignment:
                                          MainAxisAlignment.spaceBetween,
                                      children: [
                                        Expanded(
                                          child: Text(
                                            '${req.employeeName} • ${req.type.label(l10n)}',
                                            style: const TextStyle(
                                              fontWeight: FontWeight.bold,
                                            ),
                                          ),
                                        ),
                                        Chip(
                                          visualDensity: VisualDensity.compact,
                                          label: Text(req.status.label(l10n)),
                                        ),
                                      ],
                                    ),
                                    Text(
                                      req.type.isPermission
                                          ? '${req.startDate} • ${l10n.minutesShort(req.permissionMinutes ?? 0)}'
                                          : '${req.startDate} → ${req.endDate} (${l10n.deductedDaysSummary(req.deductedDays.toStringAsFixed(0))})',
                                      style: theme.textTheme.bodySmall,
                                    ),
                                    const SizedBox(height: 6),
                                    Text(req.reason),
                                    if (req.hasAttachment)
                                      Align(
                                        alignment:
                                            AlignmentDirectional.centerStart,
                                        child: TextButton.icon(
                                          onPressed: () =>
                                              _viewAttachment(context, req, l10n),
                                          icon: const Icon(Icons.attachment),
                                          label: Text(l10n.viewAttachmentButton),
                                        ),
                                      ),
                                    if (req.status == RequestStatus.pending) ...[
                                      const SizedBox(height: 10),
                                      Align(
                                        alignment:
                                            AlignmentDirectional.centerEnd,
                                        child: Wrap(
                                          spacing: 8,
                                          runSpacing: 8,
                                          children: [
                                            OutlinedButton.icon(
                                              onPressed: state.isBusy
                                                  ? null
                                                  : () => _rejectDialog(
                                                      context,
                                                      req,
                                                      notifier,
                                                      l10n),
                                              icon: const Icon(Icons.close,
                                                  size: 18),
                                              label: Text(l10n.rejectButton),
                                              style: OutlinedButton.styleFrom(
                                                foregroundColor:
                                                    theme.colorScheme.error,
                                                side: BorderSide(
                                                    color: theme
                                                        .colorScheme.error),
                                              ),
                                            ),
                                            FilledButton.icon(
                                              onPressed: state.isBusy
                                                  ? null
                                                  : () async {
                                                      await notifier.approve(
                                                          req.id, l10n);
                                                      if (!context.mounted) {
                                                        return;
                                                      }
                                                      final err = ref
                                                          .read(
                                                              adminLeaveControllerProvider)
                                                          .errorMessage;
                                                      ScaffoldMessenger.of(
                                                              context)
                                                          .showSnackBar(
                                                        SnackBar(
                                                          content: Text(
                                                            err ??
                                                                l10n
                                                                    .requestApprovedMsg,
                                                          ),
                                                        ),
                                                      );
                                                    },
                                              icon: const Icon(Icons.check,
                                                  size: 18),
                                              label: Text(l10n.approveButton),
                                            ),
                                          ],
                                        ),
                                      ),
                                    ] else if (req.status ==
                                        RequestStatus.approved)
                                      Align(
                                        alignment:
                                            AlignmentDirectional.centerEnd,
                                        child: TextButton(
                                          onPressed: state.isBusy
                                              ? null
                                              : () => notifier.cancelApproved(
                                                  req.id, l10n),
                                          child: Text(
                                            l10n.cancelApprovedLeaveButton,
                                          ),
                                        ),
                                      ),
                                  ],
                                ),
                              ),
                            );
                          },
                        ),
                ),
        ),
      ],
    );
  }

  Widget _buildBalancesTab(
    BuildContext context,
    AdminLeaveState state,
    AdminLeaveController notifier,
    AppLocalizations l10n,
  ) {
    if (state.isLoading && state.balances.isEmpty) {
      return const Center(child: CircularProgressIndicator());
    }

    return RefreshIndicator(
      onRefresh: () => notifier.loadAll(l10n),
      child: ListView.builder(
        padding: const EdgeInsets.all(16),
        itemCount: state.balances.length,
        itemBuilder: (ctx, idx) {
          final b = state.balances[idx];
          return Card(
            margin: const EdgeInsets.only(bottom: 10),
            child: ListTile(
              title: Text(
                b.employeeName,
                style: const TextStyle(fontWeight: FontWeight.w600),
              ),
              subtitle: Text(
                '${l10n.annualLeaveBalance}: ${b.annualRemainingDays}/${b.annualTotalDays} • '
                '${l10n.sickLeaveBalance}: ${b.sickRemainingDays}/${b.sickTotalDays}',
              ),
              trailing: const Icon(Icons.edit_outlined),
              onTap: () => _editBalanceDialog(context, b, notifier, l10n),
            ),
          );
        },
      ),
    );
  }

  Future<void> _rejectDialog(
    BuildContext context,
    LeaveRequestItem req,
    AdminLeaveController notifier,
    AppLocalizations l10n,
  ) async {
    final ok = await showDialog<bool>(
      context: context,
      builder: (_) => _RejectLeaveDialog(reqId: req.id, notifier: notifier),
    );
    if (ok == true && context.mounted) {
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text(l10n.requestRejectedMsg)),
      );
    }
  }

  Future<void> _editBalanceDialog(
    BuildContext context,
    LeaveBalance b,
    AdminLeaveController notifier,
    AppLocalizations l10n,
  ) async {
    await showDialog<void>(
      context: context,
      builder: (_) => _EditBalanceDialog(balance: b, notifier: notifier),
    );
  }

  Future<void> _viewAttachment(
    BuildContext context,
    LeaveRequestItem req,
    AppLocalizations l10n,
  ) async {
    try {
      final bytes = await ref
          .read(leaveRepositoryProvider)
          .downloadAttachmentBytes(req.id);
      final dir = await getTemporaryDirectory();
      final file = File('${dir.path}/${req.attachmentFileName ?? 'attachment'}');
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

class _RejectLeaveDialog extends StatefulWidget {
  final String reqId;
  final AdminLeaveController notifier;

  const _RejectLeaveDialog({required this.reqId, required this.notifier});

  @override
  State<_RejectLeaveDialog> createState() => _RejectLeaveDialogState();
}

class _RejectLeaveDialogState extends State<_RejectLeaveDialog> {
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
                .reject(widget.reqId, _reasonCtrl.text, l10n);
            if (ok && mounted) Navigator.of(context).pop(true);
          },
          child: Text(l10n.rejectButton),
        ),
      ],
    );
  }
}

class _EditBalanceDialog extends StatefulWidget {
  final LeaveBalance balance;
  final AdminLeaveController notifier;

  const _EditBalanceDialog({
    required this.balance,
    required this.notifier,
  });

  @override
  State<_EditBalanceDialog> createState() => _EditBalanceDialogState();
}

class _EditBalanceDialogState extends State<_EditBalanceDialog> {
  final _formKey = GlobalKey<FormState>();
  late final TextEditingController _annCtrl;
  late final TextEditingController _sickCtrl;

  @override
  void initState() {
    super.initState();
    _annCtrl = TextEditingController(text: '${widget.balance.annualTotalDays}');
    _sickCtrl = TextEditingController(text: '${widget.balance.sickTotalDays}');
  }

  @override
  void dispose() {
    _annCtrl.dispose();
    _sickCtrl.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final b = widget.balance;
    return AlertDialog(
      title: Text('${l10n.setBalanceTitle} (${b.year})'),
      content: Form(
        key: _formKey,
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            Text(b.employeeName),
            const SizedBox(height: 12),
            TextFormField(
              controller: _annCtrl,
              keyboardType:
                  const TextInputType.numberWithOptions(decimal: true),
              decoration:
                  InputDecoration(labelText: l10n.annualTotalDaysLabel),
              validator: (v) {
                final d = double.tryParse(v ?? '');
                return (d == null || d < 0 || d > 365)
                    ? l10n.validationRequired
                    : null;
              },
            ),
            const SizedBox(height: 10),
            TextFormField(
              controller: _sickCtrl,
              keyboardType:
                  const TextInputType.numberWithOptions(decimal: true),
              decoration: InputDecoration(labelText: l10n.sickTotalDaysLabel),
              validator: (v) {
                final d = double.tryParse(v ?? '');
                return (d == null || d < 0 || d > 365)
                    ? l10n.validationRequired
                    : null;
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
            final ok = await widget.notifier.updateBalance(
              userId: b.userId,
              annualTotal: double.parse(_annCtrl.text),
              sickTotal: double.parse(_sickCtrl.text),
              l10n: l10n,
            );
            if (ok && mounted) Navigator.of(context).pop();
          },
          child: Text(l10n.saveButton),
        ),
      ],
    );
  }
}

import 'dart:io';
import 'package:file_picker/file_picker.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:hader_mobile/core/network/api_exception.dart';
import 'package:hader_mobile/features/leave/data/leave_models.dart';
import 'package:hader_mobile/features/leave/presentation/leave_controller.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';
import 'package:intl/intl.dart';
import 'package:path_provider/path_provider.dart';
import 'package:share_plus/share_plus.dart';

class EmployeeLeaveTab extends ConsumerStatefulWidget {
  const EmployeeLeaveTab({super.key});

  @override
  ConsumerState<EmployeeLeaveTab> createState() => _EmployeeLeaveTabState();
}

class _EmployeeLeaveTabState extends ConsumerState<EmployeeLeaveTab> {
  bool _loaded = false;

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    if (!_loaded) {
      _loaded = true;
      final l10n = AppLocalizations.of(context);
      Future.microtask(
        () => ref.read(employeeLeaveControllerProvider.notifier).loadAll(l10n),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final state = ref.watch(employeeLeaveControllerProvider);
    final notifier = ref.read(employeeLeaveControllerProvider.notifier);
    final theme = Theme.of(context);

    return Scaffold(
      floatingActionButton: FloatingActionButton.extended(
        onPressed: state.isBusy ? null : () => _openCreateSheet(context, l10n),
        icon: const Icon(Icons.add),
        label: Text(l10n.newLeaveRequestButton),
      ),
      body: RefreshIndicator(
        onRefresh: () => notifier.loadAll(l10n),
        child: _buildBody(context, state, notifier, l10n, theme),
      ),
    );
  }

  Widget _buildBody(
    BuildContext context,
    EmployeeLeaveState state,
    EmployeeLeaveController notifier,
    AppLocalizations l10n,
    ThemeData theme,
  ) {
    if (state.isLoading && state.balance == null) {
      return const Center(child: CircularProgressIndicator());
    }

    if (state.errorMessage != null && state.balance == null) {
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

    final bal = state.balance;

    return ListView(
      padding: const EdgeInsets.fromLTRB(16, 16, 16, 88),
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
        if (bal != null)
          Row(
            children: [
              Expanded(
                child: _BalanceCard(
                  title: l10n.annualLeaveBalance,
                  remaining: bal.annualRemainingDays,
                  total: bal.annualTotalDays,
                  l10n: l10n,
                ),
              ),
              const SizedBox(width: 12),
              Expanded(
                child: _BalanceCard(
                  title: l10n.sickLeaveBalance,
                  remaining: bal.sickRemainingDays,
                  total: bal.sickTotalDays,
                  l10n: l10n,
                ),
              ),
            ],
          ),
        const SizedBox(height: 16),
        if (state.requests.isEmpty)
          Padding(
            padding: const EdgeInsets.symmetric(vertical: 40),
            child: Column(
              children: [
                Icon(
                  Icons.event_available_outlined,
                  size: 48,
                  color: theme.colorScheme.onSurfaceVariant,
                ),
                const SizedBox(height: 10),
                Text(
                  l10n.noLeaveRequestsFound,
                  style: theme.textTheme.bodyMedium?.copyWith(
                    color: theme.colorScheme.onSurfaceVariant,
                  ),
                ),
              ],
            ),
          )
        else
          ...state.requests.map((req) => _LeaveRequestCard(
                req: req,
                l10n: l10n,
                onCancel: req.status == RequestStatus.pending
                    ? () => notifier.cancelPending(req.id, l10n)
                    : null,
                onDownloadAttachment: req.hasAttachment
                    ? () => _downloadAndShare(context, req, l10n)
                    : null,
              )),
      ],
    );
  }

  Future<void> _downloadAndShare(
    BuildContext context,
    LeaveRequestItem req,
    AppLocalizations l10n,
  ) async {
    try {
      final bytes = await ref
          .read(leaveRepositoryProvider)
          .downloadAttachmentBytes(req.id);
      final dir = await getTemporaryDirectory();
      final name = req.attachmentFileName ?? 'attachment';
      final file = File('${dir.path}/$name');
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

  Future<void> _openCreateSheet(
    BuildContext context,
    AppLocalizations l10n,
  ) async {
    final formKey = GlobalKey<FormState>();
    final reasonCtrl = TextEditingController();
    final minsCtrl = TextEditingController(text: '60');
    var type = LeaveType.annualLeave;
    var startDate = DateTime.now();
    var endDate = DateTime.now();
    PlatformFile? pickedFile;

    await showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      showDragHandle: true,
      builder: (ctx) => StatefulBuilder(
        builder: (ctx, setLocal) => Padding(
          padding: EdgeInsets.fromLTRB(
            20,
            0,
            20,
            20 + MediaQuery.of(ctx).viewInsets.bottom,
          ),
          child: SingleChildScrollView(
            child: Form(
              key: formKey,
              child: Column(
                mainAxisSize: MainAxisSize.min,
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Text(
                    l10n.newLeaveRequestButton,
                    style: Theme.of(ctx).textTheme.titleLarge,
                  ),
                  const SizedBox(height: 12),
                  DropdownButtonFormField<LeaveType>(
                    value: type,
                    decoration: InputDecoration(labelText: l10n.leaveTypeLabel),
                    items: LeaveType.values
                        .map(
                          (t) => DropdownMenuItem(
                            value: t,
                            child: Text(t.label(l10n)),
                          ),
                        )
                        .toList(),
                    onChanged: (v) {
                      if (v == null) return;
                      setLocal(() {
                        type = v;
                        if (type.isPermission) endDate = startDate;
                      });
                    },
                  ),
                  const SizedBox(height: 12),
                  Row(
                    children: [
                      Expanded(
                        child: OutlinedButton.icon(
                          onPressed: () async {
                            final picked = await showDatePicker(
                              context: ctx,
                              initialDate: startDate,
                              firstDate: DateTime(2024),
                              lastDate: DateTime(2030),
                            );
                            if (picked != null) {
                              setLocal(() {
                                startDate = picked;
                                if (type.isPermission ||
                                    endDate.isBefore(startDate)) {
                                  endDate = startDate;
                                }
                              });
                            }
                          },
                          icon: const Icon(Icons.calendar_today, size: 16),
                          label: Text(
                            '${type.isPermission ? l10n.permissionDateLabel : l10n.startDateLabel}: ${DateFormat('yyyy-MM-dd').format(startDate)}',
                          ),
                        ),
                      ),
                      if (!type.isPermission) ...[
                        const SizedBox(width: 8),
                        Expanded(
                          child: OutlinedButton.icon(
                            onPressed: () async {
                              final picked = await showDatePicker(
                                context: ctx,
                                initialDate: endDate.isBefore(startDate)
                                    ? startDate
                                    : endDate,
                                firstDate: startDate,
                                lastDate: DateTime(startDate.year, 12, 31),
                              );
                              if (picked != null) {
                                setLocal(() => endDate = picked);
                              }
                            },
                            icon: const Icon(Icons.event, size: 16),
                            label: Text(
                              '${l10n.endDateLabel}: ${DateFormat('yyyy-MM-dd').format(endDate)}',
                            ),
                          ),
                        ),
                      ],
                    ],
                  ),
                  if (type.isPermission) ...[
                    const SizedBox(height: 12),
                    TextFormField(
                      controller: minsCtrl,
                      keyboardType: TextInputType.number,
                      decoration: InputDecoration(
                        labelText: l10n.permissionMinutesLabel,
                      ),
                      validator: (v) {
                        final m = int.tryParse(v ?? '');
                        if (m == null || m < 1 || m > 480) {
                          return l10n.validationRequired;
                        }
                        return null;
                      },
                    ),
                  ],
                  const SizedBox(height: 12),
                  TextFormField(
                    controller: reasonCtrl,
                    maxLines: 2,
                    decoration: InputDecoration(labelText: l10n.reasonLabel),
                    validator: (v) => (v == null || v.trim().length < 3)
                        ? l10n.validationRequired
                        : null,
                  ),
                  const SizedBox(height: 10),
                  OutlinedButton.icon(
                    onPressed: () async {
                      final res = await FilePicker.platform.pickFiles(
                        type: FileType.custom,
                        allowedExtensions: ['pdf', 'jpg', 'jpeg', 'png'],
                      );
                      if (res != null && res.files.isNotEmpty) {
                        setLocal(() => pickedFile = res.files.first);
                      }
                    },
                    icon: const Icon(Icons.attach_file),
                    label: Text(pickedFile?.name ?? l10n.attachFileButton),
                  ),
                  const SizedBox(height: 14),
                  FilledButton(
                    onPressed: () async {
                      if (!formKey.currentState!.validate()) return;
                      final fmt = DateFormat('yyyy-MM-dd');
                      final ok = await ref
                          .read(employeeLeaveControllerProvider.notifier)
                          .submitRequest(
                            type: type,
                            startDate: fmt.format(startDate),
                            endDate: fmt.format(
                              type.isPermission ? startDate : endDate,
                            ),
                            permissionMinutes: type.isPermission
                                ? int.parse(minsCtrl.text)
                                : null,
                            reason: reasonCtrl.text,
                            attachmentPath: pickedFile?.path,
                            attachmentFileName: pickedFile?.name,
                            l10n: l10n,
                          );
                      if (ok && ctx.mounted) Navigator.of(ctx).pop();
                    },
                    child: Text(l10n.saveButton),
                  ),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }
}

class _BalanceCard extends StatelessWidget {
  final String title;
  final double remaining;
  final double total;
  final AppLocalizations l10n;

  const _BalanceCard({
    required this.title,
    required this.remaining,
    required this.total,
    required this.l10n,
  });

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(14),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(title, style: theme.textTheme.labelMedium),
            const SizedBox(height: 6),
            Text(
              l10n.remainingOfTotal(
                remaining.toStringAsFixed(remaining % 1 == 0 ? 0 : 1),
                total.toStringAsFixed(total % 1 == 0 ? 0 : 1),
              ),
              style: theme.textTheme.titleSmall?.copyWith(
                fontWeight: FontWeight.bold,
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _LeaveRequestCard extends StatelessWidget {
  final LeaveRequestItem req;
  final AppLocalizations l10n;
  final VoidCallback? onCancel;
  final VoidCallback? onDownloadAttachment;

  const _LeaveRequestCard({
    required this.req,
    required this.l10n,
    this.onCancel,
    this.onDownloadAttachment,
  });

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final statusColor = switch (req.status) {
      RequestStatus.approved => Colors.green,
      RequestStatus.rejected => theme.colorScheme.error,
      RequestStatus.cancelled => theme.colorScheme.outline,
      RequestStatus.pending => Colors.orange,
    };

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
                  req.type.label(l10n),
                  style: const TextStyle(fontWeight: FontWeight.bold),
                ),
                Chip(
                  visualDensity: VisualDensity.compact,
                  label: Text(
                    req.status.label(l10n),
                    style: TextStyle(color: statusColor),
                  ),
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
            if (req.rejectionReason != null && req.rejectionReason!.isNotEmpty)
              Padding(
                padding: const EdgeInsets.only(top: 6),
                child: Text(
                  '${l10n.rejectionReasonLabel}: ${req.rejectionReason}',
                  style: TextStyle(color: theme.colorScheme.error),
                ),
              ),
            if (onDownloadAttachment != null || onCancel != null) ...[
              const SizedBox(height: 8),
              Row(
                mainAxisAlignment: MainAxisAlignment.end,
                children: [
                  if (onDownloadAttachment != null)
                    TextButton.icon(
                      onPressed: onDownloadAttachment,
                      icon: const Icon(Icons.attachment, size: 18),
                      label: Text(l10n.viewAttachmentButton),
                    ),
                  if (onCancel != null)
                    TextButton(
                      onPressed: onCancel,
                      child: Text(l10n.cancelRequestButton),
                    ),
                ],
              ),
            ],
          ],
        ),
      ),
    );
  }
}

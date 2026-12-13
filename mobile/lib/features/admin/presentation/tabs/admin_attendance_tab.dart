import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:hader_mobile/core/network/api_exception.dart';
import 'package:hader_mobile/features/admin/data/admin_models.dart';
import 'package:hader_mobile/features/admin/presentation/admin_controller.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';
import 'package:intl/intl.dart';

class AdminAttendanceTab extends ConsumerWidget {
  const AdminAttendanceTab({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final state = ref.watch(adminControllerProvider);
    final notifier = ref.read(adminControllerProvider.notifier);
    final theme = Theme.of(context);

    return Column(
      children: [
        Padding(
          padding: const EdgeInsets.fromLTRB(16, 12, 16, 4),
          child: DropdownButtonFormField<String?>(
            value: state.attendanceEmployeeId,
            decoration: InputDecoration(labelText: l10n.filterByEmployee),
            items: [
              DropdownMenuItem<String?>(
                value: null,
                child: Text(l10n.allEmployees),
              ),
              ...state.employees.map(
                (e) => DropdownMenuItem<String?>(
                  value: e.id,
                  child: Text(e.fullName),
                ),
              ),
            ],
            onChanged: (empId) => notifier.refreshAttendance(
              employeeId: empId,
              clearEmployee: empId == null,
              l10n: l10n,
            ),
          ),
        ),
        Padding(
          padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 4),
          child: Row(
            children: [
              Expanded(
                child: FilterChip(
                  label: Text(l10n.missingCheckOutOnly),
                  selected: state.missingCheckOutOnly,
                  onSelected: (val) => notifier.refreshAttendance(
                    missingCheckOutOnly: val,
                    l10n: l10n,
                  ),
                ),
              ),
              if (state.attendanceFrom != null)
                TextButton(
                  onPressed: () => notifier.refreshAttendance(
                    clearDates: true,
                    l10n: l10n,
                  ),
                  child: Text(l10n.clearFilter),
                ),
              OutlinedButton.icon(
                onPressed: () => _pickDateRange(context, notifier, l10n),
                icon: const Icon(Icons.date_range, size: 18),
                label: Text(l10n.filterDateRange),
              ),
            ],
          ),
        ),
        Expanded(
          child: RefreshIndicator(
            onRefresh: () => notifier.refreshAttendance(page: 1, l10n: l10n),
            child: state.attendance.isEmpty
                ? ListView(
                    children: [
                      Padding(
                        padding: const EdgeInsets.all(32),
                        child: Text(
                          l10n.noRecordsFound,
                          textAlign: TextAlign.center,
                        ),
                      ),
                    ],
                  )
                : ListView.builder(
                    padding: const EdgeInsets.all(16),
                    itemCount: state.attendance.length +
                        (state.attendancePage < state.attendanceTotalPages
                            ? 1
                            : 0),
                    itemBuilder: (ctx, idx) {
                      if (idx >= state.attendance.length) {
                        return OutlinedButton(
                          onPressed: () => notifier.refreshAttendance(
                            page: state.attendancePage + 1,
                            l10n: l10n,
                          ),
                          child: Text(l10n.loadMoreButton),
                        );
                      }

                      final item = state.attendance[idx];
                      final inStr = item.checkInUtc != null
                          ? DateFormat.Hm().format(item.checkInUtc!.toLocal())
                          : '--:--';
                      final outStr = item.checkOutUtc != null
                          ? DateFormat.Hm().format(item.checkOutUtc!.toLocal())
                          : '--:--';

                      return Card(
                        margin: const EdgeInsets.only(bottom: 10),
                        child: ListTile(
                          onTap: () =>
                              _openAttendanceDetail(context, ref, item.id, l10n),
                          title: Text(
                            '${item.employeeName} • ${item.workDate}',
                            style: const TextStyle(fontWeight: FontWeight.w600),
                          ),
                          subtitle: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              Text(
                                '${l10n.checkedInLabel}: $inStr • ${l10n.checkedOutLabel}: $outStr',
                              ),
                              if (item.isManuallyEdited || item.isMissingCheckOut)
                                Padding(
                                  padding: const EdgeInsets.only(top: 4),
                                  child: Wrap(
                                    spacing: 6,
                                    children: [
                                      if (item.isManuallyEdited)
                                        Chip(
                                          visualDensity: VisualDensity.compact,
                                          label: Text(l10n.manuallyEditedBadge),
                                        ),
                                      if (item.isMissingCheckOut)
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
                          trailing: const Icon(Icons.chevron_right),
                        ),
                      );
                    },
                  ),
          ),
        ),
      ],
    );
  }

  Future<void> _pickDateRange(
    BuildContext context,
    AdminController notifier,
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
    await notifier.refreshAttendance(
      from: fmt.format(picked.start),
      to: fmt.format(picked.end),
      page: 1,
      l10n: l10n,
    );
  }

  Future<void> _openAttendanceDetail(
    BuildContext context,
    WidgetRef ref,
    String attendanceId,
    AppLocalizations l10n,
  ) async {
    final repo = ref.read(adminRepositoryProvider);
    AttendanceDetail detail;
    try {
      detail = await repo.getAttendanceDetail(attendanceId);
    } on ApiException catch (e) {
      if (context.mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text(e.localizedMessage(l10n))),
        );
      }
      return;
    }
    if (!context.mounted) return;

    await showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      showDragHandle: true,
      builder: (ctx) => SafeArea(
        child: Padding(
          padding: const EdgeInsets.fromLTRB(20, 0, 20, 20),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Text(
                l10n.attendanceDetailsTitle,
                style: Theme.of(ctx).textTheme.titleLarge,
              ),
              const SizedBox(height: 8),
              Text('${detail.employeeName} (${detail.workDate})'),
              const Divider(height: 20),
              Text(
                '${l10n.checkedInLabel}: ${detail.checkInUtc != null ? DateFormat.yMd().add_Hm().format(detail.checkInUtc!.toLocal()) : '--'}',
              ),
              if (detail.checkInDistanceMeters != null)
                Text(
                  '${l10n.checkInDistanceLabel}: ${detail.checkInDistanceMeters!.toStringAsFixed(1)} m (±${detail.checkInAccuracyMeters?.toStringAsFixed(0)} m)',
                ),
              const SizedBox(height: 8),
              Text(
                '${l10n.checkedOutLabel}: ${detail.checkOutUtc != null ? DateFormat.yMd().add_Hm().format(detail.checkOutUtc!.toLocal()) : '--'}',
              ),
              if (detail.checkOutDistanceMeters != null)
                Text(
                  '${l10n.checkOutDistanceLabel}: ${detail.checkOutDistanceMeters!.toStringAsFixed(1)} m (±${detail.checkOutAccuracyMeters?.toStringAsFixed(0)} m)',
                ),
              const SizedBox(height: 8),
              Text(
                '${l10n.lateLabel}: ${l10n.minutesShort(detail.lateMinutes)}',
              ),
              if (detail.manualEditReason != null) ...[
                const SizedBox(height: 8),
                Text(
                  '${l10n.manualEditReasonLabel}: ${detail.manualEditReason}',
                ),
              ],
              const SizedBox(height: 16),
              FilledButton.icon(
                onPressed: () {
                  Navigator.of(ctx).pop();
                  _openManualCorrectionDialog(context, ref, detail, l10n);
                },
                icon: const Icon(Icons.edit_calendar_outlined),
                label: Text(l10n.manualCorrectionTitle),
              ),
            ],
          ),
        ),
      ),
    );
  }

  Future<void> _openManualCorrectionDialog(
    BuildContext context,
    WidgetRef ref,
    AttendanceDetail detail,
    AppLocalizations l10n,
  ) async {
    final formKey = GlobalKey<FormState>();
    final reasonCtrl = TextEditingController();
    var checkInLocal = detail.checkInUtc?.toLocal();
    var checkOutLocal = detail.checkOutUtc?.toLocal();
    final workDate = DateTime.parse(detail.workDate);

    await showDialog<void>(
      context: context,
      builder: (ctx) => StatefulBuilder(
        builder: (ctx, setLocal) => AlertDialog(
          title: Text(l10n.manualCorrectionTitle),
          content: SingleChildScrollView(
            child: Form(
              key: formKey,
              child: Column(
                mainAxisSize: MainAxisSize.min,
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  OutlinedButton.icon(
                    onPressed: () async {
                      final t = await showTimePicker(
                        context: ctx,
                        initialTime: TimeOfDay.fromDateTime(
                          checkInLocal ??
                              DateTime(
                                workDate.year,
                                workDate.month,
                                workDate.day,
                                9,
                                0,
                              ),
                        ),
                      );
                      if (t != null) {
                        setLocal(() {
                          checkInLocal = DateTime(
                            workDate.year,
                            workDate.month,
                            workDate.day,
                            t.hour,
                            t.minute,
                          );
                        });
                      }
                    },
                    icon: const Icon(Icons.login),
                    label: Text(
                      checkInLocal != null
                          ? '${l10n.checkedInLabel}: ${DateFormat.Hm().format(checkInLocal!)}'
                          : l10n.pickCheckInTime,
                    ),
                  ),
                  const SizedBox(height: 10),
                  OutlinedButton.icon(
                    onPressed: () async {
                      final t = await showTimePicker(
                        context: ctx,
                        initialTime: TimeOfDay.fromDateTime(
                          checkOutLocal ??
                              DateTime(
                                workDate.year,
                                workDate.month,
                                workDate.day,
                                17,
                                0,
                              ),
                        ),
                      );
                      if (t != null) {
                        setLocal(() {
                          checkOutLocal = DateTime(
                            workDate.year,
                            workDate.month,
                            workDate.day,
                            t.hour,
                            t.minute,
                          );
                        });
                      }
                    },
                    icon: const Icon(Icons.logout),
                    label: Text(
                      checkOutLocal != null
                          ? '${l10n.checkedOutLabel}: ${DateFormat.Hm().format(checkOutLocal!)}'
                          : l10n.pickCheckOutTime,
                    ),
                  ),
                  const SizedBox(height: 12),
                  TextFormField(
                    controller: reasonCtrl,
                    maxLines: 3,
                    decoration: InputDecoration(
                      labelText: l10n.manualEditReasonLabel,
                    ),
                    validator: (v) {
                      if (v == null || v.trim().length < 5) {
                        return l10n.manualEditReasonMin;
                      }
                      return null;
                    },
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
                if (!formKey.currentState!.validate()) return;
                try {
                  await ref
                      .read(adminRepositoryProvider)
                      .manualEditAttendance(
                        detail.id,
                        checkInUtc: checkInLocal?.toUtc(),
                        checkOutUtc: checkOutLocal?.toUtc(),
                        reason: reasonCtrl.text,
                      );
                  if (ctx.mounted) Navigator.of(ctx).pop();
                  await ref
                      .read(adminControllerProvider.notifier)
                      .refreshAttendance(page: 1, l10n: l10n);
                  await ref
                      .read(adminControllerProvider.notifier)
                      .refreshDashboard(l10n);
                  if (context.mounted) {
                    ScaffoldMessenger.of(context).showSnackBar(
                      SnackBar(content: Text(l10n.actionSuccessMsg)),
                    );
                  }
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
  }
}

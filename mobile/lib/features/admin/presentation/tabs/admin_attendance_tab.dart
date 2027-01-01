import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:hader_mobile/core/network/api_exception.dart';
import 'package:hader_mobile/core/time/company_time.dart';
import 'package:hader_mobile/features/admin/data/admin_models.dart';
import 'package:hader_mobile/features/admin/presentation/admin_controller.dart';
import 'package:hader_mobile/features/auth/data/auth_models.dart';
import 'package:hader_mobile/features/corrections/presentation/admin_corrections_screen.dart';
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
          child: Wrap(
            spacing: 8,
            runSpacing: 8,
            children: [
              FilledButton.tonalIcon(
                onPressed: () => showDialog<void>(
                  context: context,
                  builder: (_) => _ManualAttendanceDialog(
                    employees: state.employees
                        .where((e) => e.role == UserRole.employee)
                        .toList(),
                  ),
                ),
                icon: const Icon(Icons.edit_calendar_outlined, size: 18),
                label: Text(l10n.addOrCorrectAttendanceButton),
              ),
              OutlinedButton.icon(
                onPressed: () => Navigator.of(context).push(
                  MaterialPageRoute<void>(
                    builder: (_) => const AdminCorrectionsScreen(),
                  ),
                ),
                icon: const Icon(Icons.pending_actions_outlined, size: 18),
                label: Text(l10n.correctionRequestsTitle),
              ),
            ],
          ),
        ),
        Padding(
          padding: const EdgeInsets.fromLTRB(16, 6, 16, 4),
          child: DropdownButtonFormField<String?>(
            initialValue: state.attendanceEmployeeId,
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
                      final tzId = state.settings?.timeZoneId;
                      final inStr = item.checkInUtc != null
                          ? CompanyTime.formatTime(
                              item.checkInUtc!,
                              timeZoneId: tzId,
                            )
                          : '--:--';
                      final outStr = item.checkOutUtc != null
                          ? CompanyTime.formatTime(
                              item.checkOutUtc!,
                              timeZoneId: tzId,
                            )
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
                          trailing: Row(
                            mainAxisSize: MainAxisSize.min,
                            children: [
                              IconButton(
                                tooltip: l10n.manualCorrectionTitle,
                                icon: const Icon(Icons.edit_outlined),
                                onPressed: () => _openEditForItem(
                                  context,
                                  ref,
                                  item.id,
                                  l10n,
                                ),
                              ),
                              const Icon(Icons.chevron_right),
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

  Future<void> _openEditForItem(
    BuildContext context,
    WidgetRef ref,
    String attendanceId,
    AppLocalizations l10n,
  ) async {
    final repo = ref.read(adminRepositoryProvider);
    try {
      final detail = await repo.getAttendanceDetail(attendanceId);
      if (!context.mounted) return;
      await showDialog<void>(
        context: context,
        builder: (_) => _ManualAttendanceDialog(existing: detail),
      );
    } on ApiException catch (e) {
      if (context.mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text(e.localizedMessage(l10n))),
        );
      }
    }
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
                '${l10n.checkedInLabel}: ${detail.checkInUtc != null ? CompanyTime.formatDateTime(detail.checkInUtc!, timeZoneId: ref.read(adminControllerProvider).settings?.timeZoneId) : '--'}',
              ),
              if (detail.checkInDistanceMeters != null)
                Text(
                  '${l10n.checkInDistanceLabel}: ${detail.checkInDistanceMeters!.toStringAsFixed(1)} m (±${detail.checkInAccuracyMeters?.toStringAsFixed(0)} m)',
                ),
              const SizedBox(height: 8),
              Text(
                '${l10n.checkedOutLabel}: ${detail.checkOutUtc != null ? CompanyTime.formatDateTime(detail.checkOutUtc!, timeZoneId: ref.read(adminControllerProvider).settings?.timeZoneId) : '--'}',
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
                  showDialog<void>(
                    context: context,
                    builder: (_) => _ManualAttendanceDialog(existing: detail),
                  );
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
}

class _ManualAttendanceDialog extends ConsumerStatefulWidget {
  final AttendanceDetail? existing;
  final List<EmployeeListItem> employees;

  const _ManualAttendanceDialog({
    this.existing,
    this.employees = const [],
  });

  @override
  ConsumerState<_ManualAttendanceDialog> createState() =>
      _ManualAttendanceDialogState();
}

class _ManualAttendanceDialogState
    extends ConsumerState<_ManualAttendanceDialog> {
  final _formKey = GlobalKey<FormState>();
  final _reasonCtrl = TextEditingController();

  String? _selectedEmployeeId;
  late DateTime _workDate;
  DateTime? _checkInLocal;
  DateTime? _checkOutLocal;
  bool _saving = false;

  @override
  void initState() {
    super.initState();
    final existing = widget.existing;
    final tzId = ref.read(adminControllerProvider).settings?.timeZoneId;
    if (existing != null) {
      _selectedEmployeeId = existing.userId;
      _workDate = DateTime.parse(existing.workDate);
      _checkInLocal = existing.checkInUtc != null
          ? CompanyTime.toWallClock(existing.checkInUtc!, timeZoneId: tzId)
          : null;
      _checkOutLocal = existing.checkOutUtc != null
          ? CompanyTime.toWallClock(existing.checkOutUtc!, timeZoneId: tzId)
          : null;
    } else {
      _selectedEmployeeId =
          widget.employees.isNotEmpty ? widget.employees.first.id : null;
      final now = CompanyTime.nowWallClock(timeZoneId: tzId);
      _workDate = DateTime(now.year, now.month, now.day);
      _checkInLocal = DateTime(now.year, now.month, now.day, 9, 0);
      _checkOutLocal = DateTime(now.year, now.month, now.day, 17, 0);
    }
  }

  @override
  void dispose() {
    _reasonCtrl.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final isEdit = widget.existing != null;
    final dateFmt = DateFormat('yyyy-MM-dd');

    return AlertDialog(
      title: Text(
        isEdit ? l10n.manualCorrectionTitle : l10n.addOrCorrectAttendanceButton,
      ),
      content: SingleChildScrollView(
        child: Form(
          key: _formKey,
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              if (!isEdit) ...[
                DropdownButtonFormField<String>(
                  initialValue: _selectedEmployeeId,
                  decoration: InputDecoration(labelText: l10n.selectEmployeeLabel),
                  items: widget.employees
                      .map(
                        (e) => DropdownMenuItem(
                          value: e.id,
                          child: Text(e.fullName),
                        ),
                      )
                      .toList(),
                  onChanged: (v) => setState(() => _selectedEmployeeId = v),
                  validator: (v) =>
                      (v == null || v.isEmpty) ? l10n.validationRequired : null,
                ),
                const SizedBox(height: 10),
                OutlinedButton.icon(
                  onPressed: () async {
                    final picked = await showDatePicker(
                      context: context,
                      initialDate: _workDate,
                      firstDate: DateTime(2024, 1, 1),
                      lastDate: DateTime.now(),
                    );
                    if (picked != null && mounted) {
                      setState(() {
                        _workDate = picked;
                        if (_checkInLocal != null) {
                          _checkInLocal = DateTime(
                            picked.year,
                            picked.month,
                            picked.day,
                            _checkInLocal!.hour,
                            _checkInLocal!.minute,
                          );
                        }
                        if (_checkOutLocal != null) {
                          _checkOutLocal = DateTime(
                            picked.year,
                            picked.month,
                            picked.day,
                            _checkOutLocal!.hour,
                            _checkOutLocal!.minute,
                          );
                        }
                      });
                    }
                  },
                  icon: const Icon(Icons.calendar_today, size: 18),
                  label: Text('${l10n.permissionDateLabel}: ${dateFmt.format(_workDate)}'),
                ),
                const SizedBox(height: 10),
              ] else ...[
                Text(
                  '${widget.existing!.employeeName} (${widget.existing!.workDate})',
                  style: Theme.of(context).textTheme.titleSmall,
                ),
                const SizedBox(height: 10),
              ],
              Row(
                children: [
                  Expanded(
                    child: OutlinedButton.icon(
                      onPressed: () async {
                        final t = await showTimePicker(
                          context: context,
                          initialTime: TimeOfDay.fromDateTime(
                            _checkInLocal ??
                                DateTime(
                                  _workDate.year,
                                  _workDate.month,
                                  _workDate.day,
                                  9,
                                  0,
                                ),
                          ),
                        );
                        if (t != null && mounted) {
                          setState(() {
                            _checkInLocal = DateTime(
                              _workDate.year,
                              _workDate.month,
                              _workDate.day,
                              t.hour,
                              t.minute,
                            );
                          });
                        }
                      },
                      icon: const Icon(Icons.login, size: 18),
                      label: Text(
                        _checkInLocal != null
                            ? '${l10n.checkedInLabel}: ${DateFormat.Hm().format(_checkInLocal!)}'
                            : l10n.pickCheckInTime,
                      ),
                    ),
                  ),
                  if (_checkInLocal != null)
                    IconButton(
                      tooltip: l10n.clearTimeLabel,
                      icon: const Icon(Icons.clear, size: 18),
                      onPressed: () => setState(() {
                        _checkInLocal = null;
                        _checkOutLocal = null;
                      }),
                    ),
                ],
              ),
              const SizedBox(height: 10),
              Row(
                children: [
                  Expanded(
                    child: OutlinedButton.icon(
                      onPressed: () async {
                        final t = await showTimePicker(
                          context: context,
                          initialTime: TimeOfDay.fromDateTime(
                            _checkOutLocal ??
                                DateTime(
                                  _workDate.year,
                                  _workDate.month,
                                  _workDate.day,
                                  17,
                                  0,
                                ),
                          ),
                        );
                        if (t != null && mounted) {
                          setState(() {
                            _checkOutLocal = DateTime(
                              _workDate.year,
                              _workDate.month,
                              _workDate.day,
                              t.hour,
                              t.minute,
                            );
                          });
                        }
                      },
                      icon: const Icon(Icons.logout, size: 18),
                      label: Text(
                        _checkOutLocal != null
                            ? '${l10n.checkedOutLabel}: ${DateFormat.Hm().format(_checkOutLocal!)}'
                            : l10n.pickCheckOutTime,
                      ),
                    ),
                  ),
                  if (_checkOutLocal != null)
                    IconButton(
                      tooltip: l10n.clearTimeLabel,
                      icon: const Icon(Icons.clear, size: 18),
                      onPressed: () => setState(() => _checkOutLocal = null),
                    ),
                ],
              ),
              const SizedBox(height: 12),
              TextFormField(
                controller: _reasonCtrl,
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
          onPressed: _saving ? null : () => Navigator.of(context).pop(),
          child: Text(l10n.cancelLabel),
        ),
        FilledButton(
          onPressed: _saving ? null : () => _submit(l10n, isEdit),
          child: Text(l10n.saveButton),
        ),
      ],
    );
  }

  Future<void> _submit(AppLocalizations l10n, bool isEdit) async {
    if (!_formKey.currentState!.validate()) return;
    setState(() => _saving = true);
    try {
      final repo = ref.read(adminRepositoryProvider);
      final tzId = ref.read(adminControllerProvider).settings?.timeZoneId;
      DateTime? toUtc(DateTime? wall) => wall == null
          ? null
          : CompanyTime.wallClockToUtc(
              year: wall.year,
              month: wall.month,
              day: wall.day,
              hour: wall.hour,
              minute: wall.minute,
              timeZoneId: tzId,
            );
      if (isEdit) {
        await repo.manualEditAttendance(
          widget.existing!.id,
          checkInUtc: toUtc(_checkInLocal),
          checkOutUtc: toUtc(_checkOutLocal),
          reason: _reasonCtrl.text,
        );
      } else {
        await repo.manualUpsertAttendance(
          userId: _selectedEmployeeId!,
          workDate: DateFormat('yyyy-MM-dd').format(_workDate),
          checkInUtc: toUtc(_checkInLocal),
          checkOutUtc: toUtc(_checkOutLocal),
          reason: _reasonCtrl.text,
        );
      }

      if (mounted) {
        final messenger = ScaffoldMessenger.of(context);
        Navigator.of(context).pop();
        await ref
            .read(adminControllerProvider.notifier)
            .refreshAttendance(page: 1, l10n: l10n);
        await ref.read(adminControllerProvider.notifier).refreshDashboard(l10n);
        messenger.showSnackBar(SnackBar(content: Text(l10n.actionSuccessMsg)));
      }
    } on ApiException catch (e) {
      if (mounted) {
        setState(() => _saving = false);
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text(e.localizedMessage(l10n))),
        );
      }
    }
  }
}

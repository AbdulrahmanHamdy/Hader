import 'dart:io';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:hader_mobile/core/network/api_exception.dart';
import 'package:hader_mobile/features/admin/data/admin_models.dart';
import 'package:hader_mobile/features/admin/presentation/admin_controller.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';
import 'package:path_provider/path_provider.dart';
import 'package:share_plus/share_plus.dart';

class AdminReportsScreen extends ConsumerStatefulWidget {
  const AdminReportsScreen({super.key});

  @override
  ConsumerState<AdminReportsScreen> createState() => _AdminReportsScreenState();
}

class _AdminReportsScreenState extends ConsumerState<AdminReportsScreen> {
  late int _year;
  late int _month;
  bool _loading = true;
  bool _exporting = false;
  List<MonthlyReportRow> _rows = const [];
  String? _error;

  @override
  void initState() {
    super.initState();
    final now = DateTime.now();
    _year = now.year;
    _month = now.month;
    Future.microtask(_load);
  }

  Future<void> _load() async {
    setState(() {
      _loading = true;
      _error = null;
    });
    try {
      final rows = await ref
          .read(adminRepositoryProvider)
          .getMonthlyReport(year: _year, month: _month);
      if (mounted) {
        setState(() {
          _rows = rows;
          _loading = false;
        });
      }
    } on ApiException catch (e) {
      if (mounted) {
        setState(() {
          _loading = false;
          _error = e.localizedMessage(AppLocalizations.of(context));
        });
      }
    }
  }

  Future<void> _exportExcel() async {
    setState(() => _exporting = true);
    try {
      final bytes = await ref
          .read(adminRepositoryProvider)
          .exportMonthlyReportBytes(year: _year, month: _month);
      final dir = await getTemporaryDirectory();
      final file = File(
        '${dir.path}/hader-attendance-$_year-${_month.toString().padLeft(2, '0')}.xlsx',
      );
      await file.writeAsBytes(bytes, flush: true);
      await Share.shareXFiles([XFile(file.path)]);
    } on ApiException catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text(e.localizedMessage(AppLocalizations.of(context))),
          ),
        );
      }
    } finally {
      if (mounted) setState(() => _exporting = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.monthlyReportsButton),
        actions: [
          IconButton(
            tooltip: l10n.exportExcelButton,
            onPressed: _exporting ? null : _exportExcel,
            icon: _exporting
                ? const SizedBox(
                    width: 18,
                    height: 18,
                    child: CircularProgressIndicator(strokeWidth: 2),
                  )
                : const Icon(Icons.download_outlined),
          ),
        ],
      ),
      body: Column(
        children: [
          Padding(
            padding: const EdgeInsets.all(12),
            child: Row(
              mainAxisAlignment: MainAxisAlignment.center,
              children: [
                IconButton(
                  onPressed: () {
                    final prev = DateTime(_year, _month - 1);
                    setState(() {
                      _year = prev.year;
                      _month = prev.month;
                    });
                    _load();
                  },
                  icon: const Icon(Icons.chevron_left),
                ),
                Text(
                  '$_year-${_month.toString().padLeft(2, '0')}',
                  style: Theme.of(context).textTheme.titleMedium,
                ),
                IconButton(
                  onPressed: () {
                    final next = DateTime(_year, _month + 1);
                    setState(() {
                      _year = next.year;
                      _month = next.month;
                    });
                    _load();
                  },
                  icon: const Icon(Icons.chevron_right),
                ),
              ],
            ),
          ),
          if (_error != null)
            Padding(
              padding: const EdgeInsets.all(16),
              child: Text(
                _error!,
                style: TextStyle(color: Theme.of(context).colorScheme.error),
              ),
            ),
          Expanded(
            child: _loading
                ? const Center(child: CircularProgressIndicator())
                : ListView.builder(
                    padding: const EdgeInsets.all(16),
                    itemCount: _rows.length,
                    itemBuilder: (ctx, idx) {
                      final r = _rows[idx];
                      return Card(
                        margin: const EdgeInsets.only(bottom: 10),
                        child: ListTile(
                          title: Text(
                            r.fullName,
                            style: const TextStyle(fontWeight: FontWeight.w600),
                          ),
                          subtitle: Text(
                            '${l10n.presentDaysLabel}: ${r.presentDays}/${r.expectedWorkingDays} • '
                            '${l10n.absentDaysLabel}: ${r.absentDays}\n'
                            '${l10n.totalLateLabel}: ${l10n.minutesShort(r.lateMinutes)} • '
                            '${l10n.totalWorkedLabel}: ${l10n.hoursMinutesFormat(r.workedMinutes ~/ 60, r.workedMinutes % 60)}',
                          ),
                        ),
                      );
                    },
                  ),
          ),
        ],
      ),
    );
  }
}

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:hader_mobile/core/network/api_exception.dart';
import 'package:hader_mobile/core/time/company_time.dart';
import 'package:hader_mobile/features/admin/data/admin_models.dart';
import 'package:hader_mobile/features/admin/presentation/admin_controller.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';

class AdminAuditLogsScreen extends ConsumerStatefulWidget {
  const AdminAuditLogsScreen({super.key});

  @override
  ConsumerState<AdminAuditLogsScreen> createState() =>
      _AdminAuditLogsScreenState();
}

class _AdminAuditLogsScreenState extends ConsumerState<AdminAuditLogsScreen> {
  final List<AuditLogItem> _items = [];
  int _page = 1;
  int _totalPages = 1;
  bool _loading = true;
  String? _error;

  @override
  void initState() {
    super.initState();
    Future.microtask(() => _load(page: 1));
  }

  Future<void> _load({required int page}) async {
    setState(() {
      _loading = true;
      _error = null;
    });
    try {
      final res =
          await ref.read(adminRepositoryProvider).getAuditLogs(page: page);
      if (mounted) {
        setState(() {
          if (page == 1) _items.clear();
          _items.addAll(res.items);
          _page = res.page;
          _totalPages = res.totalPages;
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

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final theme = Theme.of(context);

    return Scaffold(
      appBar: AppBar(title: Text(l10n.auditLogsButton)),
      body: RefreshIndicator(
        onRefresh: () => _load(page: 1),
        child: _loading && _items.isEmpty
            ? const Center(child: CircularProgressIndicator())
            : _error != null && _items.isEmpty
                ? Center(child: Text(_error!))
                : ListView.builder(
                    padding: const EdgeInsets.all(16),
                    itemCount: _items.length + (_page < _totalPages ? 1 : 0),
                    itemBuilder: (ctx, idx) {
                      if (idx >= _items.length) {
                        return OutlinedButton(
                          onPressed: () => _load(page: _page + 1),
                          child: Text(l10n.loadMoreButton),
                        );
                      }
                      final log = _items[idx];
                      return Card(
                        margin: const EdgeInsets.only(bottom: 10),
                        child: ExpansionTile(
                          title: Text(
                            log.action,
                            style: const TextStyle(fontWeight: FontWeight.w600),
                          ),
                          subtitle: Text(
                            '${log.actorName ?? 'System'} • ${log.entity} • '
                            '${CompanyTime.formatDateTime(log.createdAtUtc)}',
                          ),
                          childrenPadding: const EdgeInsets.fromLTRB(16, 0, 16, 12),
                          expandedCrossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            if (log.ipAddress != null)
                              Text('IP: ${log.ipAddress}'),
                            if (log.entityId != null)
                              Text('ID: ${log.entityId}'),
                            if (log.oldValue != null) ...[
                              const SizedBox(height: 6),
                              Text(
                                'Old: ${log.oldValue}',
                                style: theme.textTheme.bodySmall,
                              ),
                            ],
                            if (log.newValue != null) ...[
                              const SizedBox(height: 4),
                              Text(
                                'New: ${log.newValue}',
                                style: theme.textTheme.bodySmall,
                              ),
                            ],
                          ],
                        ),
                      );
                    },
                  ),
      ),
    );
  }
}

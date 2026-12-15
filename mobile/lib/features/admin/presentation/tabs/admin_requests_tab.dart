import 'package:flutter/material.dart';
import 'package:hader_mobile/features/corrections/presentation/admin_corrections_screen.dart';
import 'package:hader_mobile/features/leave/presentation/admin_leave_screen.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';

class AdminRequestsTab extends StatelessWidget {
  const AdminRequestsTab({super.key});

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final theme = Theme.of(context);

    return DefaultTabController(
      length: 2,
      child: Column(
        children: [
          Material(
            color: theme.colorScheme.surface,
            child: TabBar(
              tabs: [
                Tab(
                  icon: const Icon(Icons.event_note_outlined, size: 18),
                  text: l10n.leaveManagementTitle,
                ),
                Tab(
                  icon: const Icon(Icons.edit_calendar_outlined, size: 18),
                  text: l10n.correctionRequestsTitle,
                ),
              ],
            ),
          ),
          const Expanded(
            child: TabBarView(
              children: [
                AdminLeaveScreen(embedded: true),
                AdminCorrectionsScreen(embedded: true),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:hader_mobile/features/auth/presentation/widgets/app_controls_bar.dart';
import 'package:hader_mobile/features/employee/presentation/employee_controller.dart';
import 'package:hader_mobile/features/employee/presentation/tabs/employee_account_tab.dart';
import 'package:hader_mobile/features/employee/presentation/tabs/employee_history_tab.dart';
import 'package:hader_mobile/features/employee/presentation/tabs/employee_home_tab.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';

class EmployeeShellScreen extends ConsumerStatefulWidget {
  const EmployeeShellScreen({super.key});

  @override
  ConsumerState<EmployeeShellScreen> createState() =>
      _EmployeeShellScreenState();
}

class _EmployeeShellScreenState extends ConsumerState<EmployeeShellScreen> {
  int _tabIndex = 0;
  bool _initialized = false;

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    if (!_initialized) {
      _initialized = true;
      final l10n = AppLocalizations.of(context);
      Future.microtask(
        () => ref.read(employeeControllerProvider.notifier).refreshAll(l10n),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);

    final pages = const [
      EmployeeHomeTab(),
      EmployeeHistoryTab(),
      EmployeeAccountTab(),
    ];

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.employeeHomeTitle),
        actions: const [AppControlsActions()],
      ),
      body: IndexedStack(index: _tabIndex, children: pages),
      bottomNavigationBar: NavigationBar(
        selectedIndex: _tabIndex,
        onDestinationSelected: (idx) => setState(() => _tabIndex = idx),
        destinations: [
          NavigationDestination(
            icon: const Icon(Icons.fingerprint),
            label: l10n.navToday,
          ),
          NavigationDestination(
            icon: const Icon(Icons.history),
            label: l10n.navHistory,
          ),
          NavigationDestination(
            icon: const Icon(Icons.person_outline),
            label: l10n.navAccount,
          ),
        ],
      ),
    );
  }
}

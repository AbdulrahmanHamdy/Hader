import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:hader_mobile/features/admin/presentation/admin_shell_screen.dart';
import 'package:hader_mobile/features/auth/data/auth_models.dart';
import 'package:hader_mobile/features/auth/presentation/auth_controller.dart';
import 'package:hader_mobile/features/auth/presentation/screens/biometric_blocked_screen.dart';
import 'package:hader_mobile/features/auth/presentation/screens/change_password_screen.dart';
import 'package:hader_mobile/features/auth/presentation/screens/login_screen.dart';
import 'package:hader_mobile/features/auth/presentation/screens/recovery_login_screen.dart';
import 'package:hader_mobile/features/auth/presentation/screens/register_device_screen.dart';
import 'package:hader_mobile/features/announcements/presentation/employee_announcements_screen.dart';
import 'package:hader_mobile/features/employee/presentation/employee_shell_screen.dart';
import 'package:hader_mobile/features/notifications/presentation/notifications_screen.dart';
import 'package:hader_mobile/features/payroll/presentation/employee_payslips_screen.dart';

class _RouterNotifier extends ChangeNotifier {
  _RouterNotifier(this._ref) {
    _ref.listen<AuthState>(authControllerProvider, (_, _) => notifyListeners());
  }

  final Ref _ref;
}

final appRouterProvider = Provider<GoRouter>((ref) {
  final notifier = _RouterNotifier(ref);

  return GoRouter(
    initialLocation: '/splash',
    refreshListenable: notifier,
    redirect: (context, state) {
      final auth = ref.read(authControllerProvider);
      final loc = state.matchedLocation;

      switch (auth.status) {
        case AuthStatus.initializing:
          return loc == '/splash' ? null : '/splash';
        case AuthStatus.biometricBlocked:
          return loc == '/biometric-blocked' ? null : '/biometric-blocked';
        case AuthStatus.mustChangePassword:
          return loc == '/change-password' ? null : '/change-password';
        case AuthStatus.mustRegisterDevice:
          return loc == '/register-device' ? null : '/register-device';
        case AuthStatus.unauthenticated:
          if (loc == '/login' || loc == '/recovery') {
            return null;
          }
          return '/login';
        case AuthStatus.authenticated:
          final isAdmin = auth.user?.role == UserRole.admin;
          final target = isAdmin ? '/admin' : '/employee';
          if (loc == '/splash' ||
              loc == '/login' ||
              loc == '/recovery' ||
              loc == '/change-password' ||
              loc == '/register-device' ||
              loc == '/biometric-blocked') {
            return target;
          }
          if (isAdmin && !loc.startsWith('/admin')) {
            return '/admin';
          }
          if (!isAdmin && !loc.startsWith('/employee')) {
            return '/employee';
          }
          return null;
      }
    },
    routes: [
      GoRoute(
        path: '/splash',
        builder: (_, __) => const Scaffold(
          body: Center(child: CircularProgressIndicator()),
        ),
      ),
      GoRoute(
        path: '/biometric-blocked',
        builder: (_, __) => const BiometricBlockedScreen(),
      ),
      GoRoute(
        path: '/login',
        builder: (_, __) => const LoginScreen(),
      ),
      GoRoute(
        path: '/recovery',
        builder: (_, __) => const RecoveryLoginScreen(),
      ),
      GoRoute(
        path: '/change-password',
        builder: (_, __) => const ChangePasswordScreen(),
      ),
      GoRoute(
        path: '/register-device',
        builder: (_, __) => const RegisterDeviceScreen(),
      ),
      GoRoute(
        path: '/employee',
        builder: (_, __) => const EmployeeShellScreen(),
      ),
      GoRoute(
        path: '/employee/announcements',
        builder: (_, __) => const EmployeeAnnouncementsScreen(),
      ),
      GoRoute(
        path: '/employee/payslips',
        builder: (_, __) => const EmployeePayslipsScreen(),
      ),
      GoRoute(
        path: '/employee/notifications',
        builder: (_, __) => const NotificationsScreen(),
      ),
      GoRoute(
        path: '/admin',
        builder: (_, __) => const AdminShellScreen(),
      ),
      GoRoute(
        path: '/admin/notifications',
        builder: (_, __) => const NotificationsScreen(),
      ),
    ],
  );
});

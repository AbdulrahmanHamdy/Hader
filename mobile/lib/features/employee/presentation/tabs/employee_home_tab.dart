import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:hader_mobile/core/location/location_service.dart';
import 'package:hader_mobile/core/time/company_time.dart';
import 'package:hader_mobile/features/employee/presentation/employee_controller.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';

class EmployeeHomeTab extends ConsumerWidget {
  const EmployeeHomeTab({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final state = ref.watch(employeeControllerProvider);
    final notifier = ref.read(employeeControllerProvider.notifier);
    final locationService = ref.read(locationServiceProvider);
    final theme = Theme.of(context);

    if (state.isLoading && state.status == null) {
      return const Center(child: CircularProgressIndicator());
    }

    final status = state.status;
    final today = status?.today;

    return RefreshIndicator(
      onRefresh: () => notifier.refreshAll(l10n),
      child: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          if (state.errorMessage != null) ...[
            _BannerBox(
              color: theme.colorScheme.errorContainer,
              textColor: theme.colorScheme.onErrorContainer,
              icon: Icons.error_outline,
              text: state.errorMessage!,
            ),
            const SizedBox(height: 12),
          ],
          if (state.feedbackMessage != null) ...[
            _BannerBox(
              color: theme.colorScheme.primaryContainer,
              textColor: theme.colorScheme.onPrimaryContainer,
              icon: Icons.check_circle_outline,
              text: state.feedbackMessage!,
            ),
            const SizedBox(height: 12),
          ],
          if (status != null && status.isHoliday) ...[
            _BannerBox(
              color: theme.colorScheme.tertiaryContainer,
              textColor: theme.colorScheme.onTertiaryContainer,
              icon: Icons.celebration_outlined,
              text: l10n.holidayBanner(status.holidayName ?? ''),
            ),
            const SizedBox(height: 12),
          ] else if (status != null && status.isWeekend) ...[
            _BannerBox(
              color: theme.colorScheme.secondaryContainer,
              textColor: theme.colorScheme.onSecondaryContainer,
              icon: Icons.weekend_outlined,
              text: l10n.weekendBanner,
            ),
            const SizedBox(height: 12),
          ],
          _GeofenceStatusCard(
            state: state,
            l10n: l10n,
            onRefreshLocation: notifier.refreshLocationOnly,
            onOpenAppSettings: locationService.openAppSettings,
            onOpenLocationSettings: locationService.openLocationSettings,
          ),
          const SizedBox(height: 16),
          Card(
            child: Padding(
              padding: const EdgeInsets.all(20),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Row(
                    mainAxisAlignment: MainAxisAlignment.spaceBetween,
                    children: [
                      Text(
                        l10n.todayAttendanceTitle,
                        style: theme.textTheme.titleMedium?.copyWith(
                          fontWeight: FontWeight.bold,
                        ),
                      ),
                      if (status != null)
                        Text(
                          status.workDate,
                          style: theme.textTheme.bodySmall,
                        ),
                    ],
                  ),
                  const SizedBox(height: 14),
                  if (today == null || today.checkInUtc == null)
                    Text(
                      l10n.notCheckedInYet,
                      style: theme.textTheme.bodyMedium?.copyWith(
                        color: theme.colorScheme.onSurfaceVariant,
                      ),
                    )
                  else ...[
                    Row(
                      children: [
                        Expanded(
                          child: _MetricTile(
                            label: l10n.checkedInLabel,
                            value: _formatCompanyTime(
                              today.checkInUtc!,
                              status?.timeZoneId,
                            ),
                          ),
                        ),
                        Expanded(
                          child: _MetricTile(
                            label: l10n.checkedOutLabel,
                            value: today.checkOutUtc != null
                                ? _formatCompanyTime(
                                    today.checkOutUtc!,
                                    status?.timeZoneId,
                                  )
                                : '--:--',
                          ),
                        ),
                      ],
                    ),
                    const SizedBox(height: 12),
                    Row(
                      children: [
                        Expanded(
                          child: _MetricTile(
                            label: l10n.lateLabel,
                            value: l10n.minutesShort(today.lateMinutes),
                          ),
                        ),
                        Expanded(
                          child: _MetricTile(
                            label: l10n.workedLabel,
                            value: today.workedMinutes != null
                                ? l10n.hoursMinutesFormat(
                                    today.workedMinutes! ~/ 60,
                                    today.workedMinutes! % 60,
                                  )
                                : '--',
                          ),
                        ),
                      ],
                    ),
                    if (today.isManuallyEdited) ...[
                      const SizedBox(height: 10),
                      Align(
                        alignment: AlignmentDirectional.centerStart,
                        child: Chip(
                          avatar: const Icon(Icons.edit_note, size: 16),
                          label: Text(l10n.manuallyEditedBadge),
                        ),
                      ),
                    ],
                  ],
                ],
              ),
            ),
          ),
          const SizedBox(height: 20),
          Row(
            children: [
              Expanded(
                child: FilledButton.icon(
                  onPressed: state.canCheckIn
                      ? () => notifier.performCheckIn(l10n)
                      : null,
                  icon: state.isActionBusy
                      ? const SizedBox(
                          width: 18,
                          height: 18,
                          child: CircularProgressIndicator(strokeWidth: 2),
                        )
                      : const Icon(Icons.login),
                  label: Text(l10n.checkInButton),
                ),
              ),
              const SizedBox(width: 12),
              Expanded(
                child: FilledButton.tonalIcon(
                  onPressed: state.canCheckOut
                      ? () => notifier.performCheckOut(l10n)
                      : null,
                  icon: const Icon(Icons.logout),
                  label: Text(l10n.checkOutButton),
                ),
              ),
            ],
          ),
        ],
      ),
    );
  }

  String _formatCompanyTime(DateTime utc, String? timeZoneId) {
    return CompanyTime.formatTime(utc, timeZoneId: timeZoneId);
  }
}

class _GeofenceStatusCard extends StatelessWidget {
  final EmployeeState state;
  final AppLocalizations l10n;
  final VoidCallback onRefreshLocation;
  final VoidCallback onOpenAppSettings;
  final VoidCallback onOpenLocationSettings;

  const _GeofenceStatusCard({
    required this.state,
    required this.l10n,
    required this.onRefreshLocation,
    required this.onOpenAppSettings,
    required this.onOpenLocationSettings,
  });

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final office = state.status?.office;
    final loc = state.location;
    final dist = state.previewDistanceMeters;

    IconData icon = Icons.location_searching;
    Color accent = theme.colorScheme.primary;
    String message = l10n.refreshLocationButton;
    Widget? actionButton;

    if (state.locationError != null) {
      icon = Icons.location_off_outlined;
      accent = theme.colorScheme.error;
      switch (state.locationError!) {
        case LocationReadError.serviceDisabled:
          message = l10n.locationServiceDisabledMsg;
          actionButton = TextButton(
            onPressed: onOpenLocationSettings,
            child: Text(l10n.openSettingsButton),
          );
        case LocationReadError.permissionDenied:
          message = l10n.locationPermissionDeniedMsg;
          actionButton = TextButton(
            onPressed: onRefreshLocation,
            child: Text(l10n.grantLocationButton),
          );
        case LocationReadError.permissionDeniedForever:
          message = l10n.locationPermissionDeniedMsg;
          actionButton = TextButton(
            onPressed: onOpenAppSettings,
            child: Text(l10n.openSettingsButton),
          );
        case LocationReadError.failed:
          message = l10n.errUnknown;
      }
    } else if (loc != null && office != null && dist != null) {
      if (loc.isMocked) {
        icon = Icons.gpp_bad_outlined;
        accent = theme.colorScheme.error;
        message = l10n.mockLocationDisabledMsg;
      } else if (loc.accuracyMeters <= 0 ||
          loc.accuracyMeters > office.maxAccuracyMeters) {
        icon = Icons.gps_not_fixed;
        accent = theme.colorScheme.error;
        message = l10n.gpsPoorDisabledMsg(
          loc.accuracyMeters.toStringAsFixed(0),
          office.maxAccuracyMeters,
        );
      } else if (dist > office.allowedRadiusMeters) {
        icon = Icons.wrong_location_outlined;
        accent = theme.colorScheme.error;
        message = l10n.outsideOfficeDisabledMsg(
          dist.toStringAsFixed(0),
          office.allowedRadiusMeters,
        );
      } else {
        icon = Icons.verified_outlined;
        accent = Colors.green;
        message = l10n.insideOfficeStatus(
          dist.toStringAsFixed(0),
          office.allowedRadiusMeters,
        );
      }
    }

    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Row(
              children: [
                Icon(icon, color: accent, size: 28),
                const SizedBox(width: 12),
                Expanded(
                  child: Text(message, style: theme.textTheme.bodyMedium),
                ),
              ],
            ),
            const SizedBox(height: 8),
            Row(
              mainAxisAlignment: MainAxisAlignment.end,
              children: [
                if (actionButton != null) actionButton,
                TextButton.icon(
                  onPressed: onRefreshLocation,
                  icon: const Icon(Icons.my_location, size: 18),
                  label: Text(l10n.refreshLocationButton),
                ),
              ],
            ),
          ],
        ),
      ),
    );
  }
}

class _BannerBox extends StatelessWidget {
  final Color color;
  final Color textColor;
  final IconData icon;
  final String text;

  const _BannerBox({
    required this.color,
    required this.textColor,
    required this.icon,
    required this.text,
  });

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.all(12),
      decoration: BoxDecoration(
        color: color,
        borderRadius: BorderRadius.circular(12),
      ),
      child: Row(
        children: [
          Icon(icon, color: textColor),
          const SizedBox(width: 10),
          Expanded(
            child: Text(text, style: TextStyle(color: textColor)),
          ),
        ],
      ),
    );
  }
}

class _MetricTile extends StatelessWidget {
  final String label;
  final String value;

  const _MetricTile({required this.label, required this.value});

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(
          label,
          style: theme.textTheme.labelMedium?.copyWith(
            color: theme.colorScheme.onSurfaceVariant,
          ),
        ),
        const SizedBox(height: 2),
        Text(
          value,
          style: theme.textTheme.titleMedium?.copyWith(
            fontWeight: FontWeight.w600,
          ),
        ),
      ],
    );
  }
}

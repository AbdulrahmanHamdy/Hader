import 'package:flutter/material.dart';
import 'package:flutter_map/flutter_map.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:hader_mobile/features/admin/data/admin_models.dart';
import 'package:hader_mobile/features/admin/presentation/admin_controller.dart';
import 'package:hader_mobile/features/auth/presentation/auth_controller.dart';
import 'package:hader_mobile/features/employee/presentation/employee_controller.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';
import 'package:intl/intl.dart';
import 'package:latlong2/latlong.dart';

class AdminSettingsTab extends ConsumerStatefulWidget {
  const AdminSettingsTab({super.key});

  @override
  ConsumerState<AdminSettingsTab> createState() => _AdminSettingsTabState();
}

class _AdminSettingsTabState extends ConsumerState<AdminSettingsTab> {
  final _formKey = GlobalKey<FormState>();
  final _mapController = MapController();
  final _companyCtrl = TextEditingController();
  final _latCtrl = TextEditingController();
  final _lngCtrl = TextEditingController();
  final _radiusCtrl = TextEditingController();
  final _accuracyCtrl = TextEditingController();
  final _graceCtrl = TextEditingController();
  final _correctionWindowCtrl = TextEditingController();

  double _lat = 30.044420;
  double _lng = 31.235712;
  int _radius = 100;
  TimeOfDay _workStart = const TimeOfDay(hour: 9, minute: 0);
  TimeOfDay _workEnd = const TimeOfDay(hour: 17, minute: 0);
  Set<int> _weekendDays = {5, 6};
  String _timeZoneId = 'Africa/Cairo';
  bool _hydrated = false;

  static const _commonTimeZones = [
    'Africa/Cairo',
    'Asia/Riyadh',
    'Asia/Dubai',
    'Asia/Amman',
    'Asia/Kuwait',
    'UTC',
  ];

  @override
  void dispose() {
    _companyCtrl.dispose();
    _latCtrl.dispose();
    _lngCtrl.dispose();
    _radiusCtrl.dispose();
    _accuracyCtrl.dispose();
    _graceCtrl.dispose();
    _correctionWindowCtrl.dispose();
    super.dispose();
  }

  void _hydrateFrom(CompanySettingsModel s) {
    if (_hydrated) return;
    _hydrated = true;
    _companyCtrl.text = s.companyName;
    _lat = s.officeLatitude;
    _lng = s.officeLongitude;
    _latCtrl.text = _lat.toStringAsFixed(6);
    _lngCtrl.text = _lng.toStringAsFixed(6);
    _radius = s.allowedRadiusMeters;
    _radiusCtrl.text = '$_radius';
    _accuracyCtrl.text = '${s.maxAccuracyMeters}';
    _graceCtrl.text = '${s.lateGraceMinutes}';
    _correctionWindowCtrl.text = '${s.correctionMaxDaysBack}';
    _workStart = _parseTime(s.workStartTime);
    _workEnd = _parseTime(s.workEndTime);
    _weekendDays = s.weekendDays.toSet();
    _timeZoneId = s.timeZoneId;
  }

  TimeOfDay _parseTime(String raw) {
    final parts = raw.split(':');
    return TimeOfDay(
      hour: int.tryParse(parts[0]) ?? 9,
      minute: int.tryParse(parts.length > 1 ? parts[1] : '0') ?? 0,
    );
  }

  String _formatTimeOnly(TimeOfDay t) =>
      '${t.hour.toString().padLeft(2, '0')}:${t.minute.toString().padLeft(2, '0')}:00';

  void _setPin(LatLng point, {bool moveMap = false}) {
    setState(() {
      _lat = point.latitude;
      _lng = point.longitude;
      _latCtrl.text = _lat.toStringAsFixed(6);
      _lngCtrl.text = _lng.toStringAsFixed(6);
    });
    if (moveMap) {
      _mapController.move(point, 17);
    }
  }

  Future<void> _useCurrentLocation(AppLocalizations l10n) async {
    final res = await ref.read(locationServiceProvider).readCurrentLocation();
    if (!res.isSuccess) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text(l10n.locationPermissionDeniedMsg)),
        );
      }
      return;
    }
    final snap = res.snapshot!;
    _setPin(LatLng(snap.latitude, snap.longitude), moveMap: true);
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final state = ref.watch(adminControllerProvider);
    final notifier = ref.read(adminControllerProvider.notifier);
    final theme = Theme.of(context);

    if (state.settings != null) {
      _hydrateFrom(state.settings!);
    }

    if (state.isLoading && state.settings == null) {
      return const Center(child: CircularProgressIndicator());
    }

    final pin = LatLng(_lat, _lng);

    return ListView(
      padding: const EdgeInsets.all(16),
      children: [
        if (state.errorMessage != null) ...[
          Text(
            state.errorMessage!,
            style: TextStyle(color: theme.colorScheme.error),
          ),
          const SizedBox(height: 10),
        ],
        if (state.feedbackMessage != null) ...[
          Text(
            state.feedbackMessage!,
            style: TextStyle(color: theme.colorScheme.primary),
          ),
          const SizedBox(height: 10),
        ],
        Form(
          key: _formKey,
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Card(
                child: Padding(
                  padding: const EdgeInsets.all(16),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.stretch,
                    children: [
                      Text(
                        l10n.officeLocationTitle,
                        style: theme.textTheme.titleMedium?.copyWith(
                          fontWeight: FontWeight.bold,
                        ),
                      ),
                      const SizedBox(height: 4),
                      Text(
                        l10n.officeLocationHint,
                        style: theme.textTheme.bodySmall,
                      ),
                      const SizedBox(height: 12),
                      SizedBox(
                        height: 240,
                        child: ClipRRect(
                          borderRadius: BorderRadius.circular(12),
                          child: FlutterMap(
                            mapController: _mapController,
                            options: MapOptions(
                              initialCenter: pin,
                              initialZoom: 16,
                              onTap: (_, point) => _setPin(point),
                            ),
                            children: [
                              TileLayer(
                                urlTemplate:
                                    'https://tile.openstreetmap.org/{z}/{x}/{y}.png',
                                userAgentPackageName:
                                    'com.hader.app.hader_mobile',
                              ),
                              CircleLayer(
                                circles: [
                                  CircleMarker(
                                    point: pin,
                                    radius: _radius.toDouble(),
                                    useRadiusInMeter: true,
                                    color: theme.colorScheme.primary
                                        .withValues(alpha: 0.2),
                                    borderColor: theme.colorScheme.primary,
                                    borderStrokeWidth: 2,
                                  ),
                                ],
                              ),
                              MarkerLayer(
                                markers: [
                                  Marker(
                                    point: pin,
                                    width: 40,
                                    height: 40,
                                    child: Icon(
                                      Icons.location_pin,
                                      size: 40,
                                      color: theme.colorScheme.error,
                                    ),
                                  ),
                                ],
                              ),
                            ],
                          ),
                        ),
                      ),
                      const SizedBox(height: 10),
                      OutlinedButton.icon(
                        onPressed: () => _useCurrentLocation(l10n),
                        icon: const Icon(Icons.my_location),
                        label: Text(l10n.useCurrentLocationButton),
                      ),
                      const SizedBox(height: 12),
                      Row(
                        children: [
                          Expanded(
                            child: TextFormField(
                              controller: _latCtrl,
                              keyboardType:
                                  const TextInputType.numberWithOptions(
                                signed: true,
                                decimal: true,
                              ),
                              decoration: InputDecoration(
                                labelText: l10n.latitudeLabel,
                              ),
                              onChanged: (v) {
                                final parsed = double.tryParse(v);
                                if (parsed != null &&
                                    parsed >= -90 &&
                                    parsed <= 90) {
                                  setState(() => _lat = parsed);
                                }
                              },
                              validator: (v) {
                                final d = double.tryParse(v ?? '');
                                if (d == null || d < -90 || d > 90) {
                                  return l10n.validationRequired;
                                }
                                return null;
                              },
                            ),
                          ),
                          const SizedBox(width: 10),
                          Expanded(
                            child: TextFormField(
                              controller: _lngCtrl,
                              keyboardType:
                                  const TextInputType.numberWithOptions(
                                signed: true,
                                decimal: true,
                              ),
                              decoration: InputDecoration(
                                labelText: l10n.longitudeLabel,
                              ),
                              onChanged: (v) {
                                final parsed = double.tryParse(v);
                                if (parsed != null &&
                                    parsed >= -180 &&
                                    parsed <= 180) {
                                  setState(() => _lng = parsed);
                                }
                              },
                              validator: (v) {
                                final d = double.tryParse(v ?? '');
                                if (d == null || d < -180 || d > 180) {
                                  return l10n.validationRequired;
                                }
                                return null;
                              },
                            ),
                          ),
                        ],
                      ),
                    ],
                  ),
                ),
              ),
              const SizedBox(height: 14),
              Card(
                child: Padding(
                  padding: const EdgeInsets.all(16),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.stretch,
                    children: [
                      TextFormField(
                        controller: _companyCtrl,
                        decoration: InputDecoration(
                          labelText: l10n.companyNameLabel,
                        ),
                        validator: (v) => (v == null || v.trim().isEmpty)
                            ? l10n.validationRequired
                            : null,
                      ),
                      const SizedBox(height: 12),
                      Row(
                        children: [
                          Expanded(
                            child: TextFormField(
                              controller: _radiusCtrl,
                              keyboardType: TextInputType.number,
                              decoration: InputDecoration(
                                labelText: l10n.allowedRadiusLabel,
                              ),
                              onChanged: (v) {
                                final r = int.tryParse(v);
                                if (r != null && r >= 10 && r <= 5000) {
                                  setState(() => _radius = r);
                                }
                              },
                              validator: (v) {
                                final r = int.tryParse(v ?? '');
                                return (r == null || r < 10 || r > 5000)
                                    ? l10n.validationRequired
                                    : null;
                              },
                            ),
                          ),
                          const SizedBox(width: 10),
                          Expanded(
                            child: TextFormField(
                              controller: _accuracyCtrl,
                              keyboardType: TextInputType.number,
                              decoration: InputDecoration(
                                labelText: l10n.maxAccuracyLabel,
                              ),
                              validator: (v) {
                                final a = int.tryParse(v ?? '');
                                return (a == null || a < 5 || a > 500)
                                    ? l10n.validationRequired
                                    : null;
                              },
                            ),
                          ),
                        ],
                      ),
                      const SizedBox(height: 12),
                      Row(
                        children: [
                          Expanded(
                            child: OutlinedButton(
                              onPressed: () async {
                                final t = await showTimePicker(
                                  context: context,
                                  initialTime: _workStart,
                                );
                                if (t != null) setState(() => _workStart = t);
                              },
                              child: Text(
                                '${l10n.workStartLabel}: ${_workStart.format(context)}',
                              ),
                            ),
                          ),
                          const SizedBox(width: 10),
                          Expanded(
                            child: OutlinedButton(
                              onPressed: () async {
                                final t = await showTimePicker(
                                  context: context,
                                  initialTime: _workEnd,
                                );
                                if (t != null) setState(() => _workEnd = t);
                              },
                              child: Text(
                                '${l10n.workEndLabel}: ${_workEnd.format(context)}',
                              ),
                            ),
                          ),
                        ],
                      ),
                      const SizedBox(height: 12),
                      TextFormField(
                        controller: _graceCtrl,
                        keyboardType: TextInputType.number,
                        decoration: InputDecoration(
                          labelText: l10n.lateGraceLabel,
                        ),
                        validator: (v) {
                          final g = int.tryParse(v ?? '');
                          return (g == null || g < 0 || g > 180)
                              ? l10n.validationRequired
                              : null;
                        },
                      ),
                      const SizedBox(height: 12),
                      TextFormField(
                        controller: _correctionWindowCtrl,
                        keyboardType: TextInputType.number,
                        decoration: InputDecoration(
                          labelText: l10n.correctionWindowDaysLabel,
                        ),
                        validator: (v) {
                          final d = int.tryParse(v ?? '');
                          return (d == null || d < 1 || d > 90)
                              ? l10n.validationRequired
                              : null;
                        },
                      ),
                      const SizedBox(height: 12),
                      DropdownButtonFormField<String>(
                        value: _commonTimeZones.contains(_timeZoneId)
                            ? _timeZoneId
                            : 'Africa/Cairo',
                        decoration: InputDecoration(
                          labelText: l10n.timeZoneLabel,
                        ),
                        items: _commonTimeZones
                            .map(
                              (tz) =>
                                  DropdownMenuItem(value: tz, child: Text(tz)),
                            )
                            .toList(),
                        onChanged: (v) => setState(
                          () => _timeZoneId = v ?? 'Africa/Cairo',
                        ),
                      ),
                      const SizedBox(height: 12),
                      Text(l10n.weekendDaysLabel),
                      const SizedBox(height: 6),
                      Wrap(
                        spacing: 6,
                        children: List.generate(7, (dayIndex) {
                          final dayName = DateFormat.E(
                            Localizations.localeOf(context).languageCode,
                          ).format(DateTime(2026, 12, 6 + dayIndex)); // Sun=6
                          return FilterChip(
                            label: Text(dayName),
                            selected: _weekendDays.contains(dayIndex),
                            onSelected: (selected) {
                              setState(() {
                                if (selected) {
                                  _weekendDays.add(dayIndex);
                                } else {
                                  _weekendDays.remove(dayIndex);
                                }
                              });
                            },
                          );
                        }),
                      ),
                      const SizedBox(height: 16),
                      FilledButton(
                        onPressed: state.isActionBusy
                            ? null
                            : () async {
                                if (!_formKey.currentState!.validate()) return;
                                await notifier.saveSettings(
                                  companyName: _companyCtrl.text,
                                  officeLatitude: _lat,
                                  officeLongitude: _lng,
                                  allowedRadiusMeters:
                                      int.parse(_radiusCtrl.text),
                                  maxAccuracyMeters:
                                      int.parse(_accuracyCtrl.text),
                                  workStartTime: _formatTimeOnly(_workStart),
                                  workEndTime: _formatTimeOnly(_workEnd),
                                  lateGraceMinutes:
                                      int.parse(_graceCtrl.text),
                                  weekendDays: _weekendDays.toList()..sort(),
                                  timeZoneId: _timeZoneId,
                                  correctionMaxDaysBack:
                                      int.tryParse(_correctionWindowCtrl.text) ??
                                          7,
                                  l10n: l10n,
                                );
                              },
                        child: Text(l10n.saveSettingsButton),
                      ),
                    ],
                  ),
                ),
              ),
            ],
          ),
        ),
        const SizedBox(height: 14),
        Card(
          child: Padding(
            padding: const EdgeInsets.all(16),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Row(
                  mainAxisAlignment: MainAxisAlignment.spaceBetween,
                  children: [
                    Text(
                      l10n.holidaysTitle,
                      style: theme.textTheme.titleMedium?.copyWith(
                        fontWeight: FontWeight.bold,
                      ),
                    ),
                    TextButton.icon(
                      onPressed: () => _addHolidayDialog(context, l10n),
                      icon: const Icon(Icons.add),
                      label: Text(l10n.addHolidayButton),
                    ),
                  ],
                ),
                ...state.holidays.map(
                  (h) => ListTile(
                    contentPadding: EdgeInsets.zero,
                    title: Text(h.name),
                    subtitle: Text(h.date),
                    trailing: IconButton(
                      icon: const Icon(Icons.delete_outline),
                      onPressed: () => notifier.removeHoliday(h.id, l10n),
                    ),
                  ),
                ),
              ],
            ),
          ),
        ),
        const SizedBox(height: 14),
        OutlinedButton.icon(
          onPressed: () => ref.read(authControllerProvider.notifier).logout(),
          icon: const Icon(Icons.logout),
          label: Text(l10n.logoutButton),
        ),
      ],
    );
  }

  Future<void> _addHolidayDialog(
    BuildContext context,
    AppLocalizations l10n,
  ) async {
    final nameCtrl = TextEditingController();
    var selectedDate = DateTime.now();

    await showDialog<void>(
      context: context,
      builder: (ctx) => StatefulBuilder(
        builder: (ctx, setLocal) => AlertDialog(
          title: Text(l10n.addHolidayButton),
          content: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              TextField(
                controller: nameCtrl,
                decoration: InputDecoration(labelText: l10n.holidayNameLabel),
              ),
              const SizedBox(height: 12),
              OutlinedButton.icon(
                onPressed: () async {
                  final picked = await showDatePicker(
                    context: ctx,
                    initialDate: selectedDate,
                    firstDate: DateTime(2024),
                    lastDate: DateTime(2035),
                  );
                  if (picked != null) {
                    setLocal(() => selectedDate = picked);
                  }
                },
                icon: const Icon(Icons.calendar_today),
                label: Text(DateFormat('yyyy-MM-dd').format(selectedDate)),
              ),
            ],
          ),
          actions: [
            TextButton(
              onPressed: () => Navigator.of(ctx).pop(),
              child: Text(l10n.cancelLabel),
            ),
            FilledButton(
              onPressed: () async {
                if (nameCtrl.text.trim().isEmpty) return;
                final ok = await ref
                    .read(adminControllerProvider.notifier)
                    .addHoliday(
                      DateFormat('yyyy-MM-dd').format(selectedDate),
                      nameCtrl.text,
                      l10n,
                    );
                if (ok && ctx.mounted) Navigator.of(ctx).pop();
              },
              child: Text(l10n.saveButton),
            ),
          ],
        ),
      ),
    );
  }
}

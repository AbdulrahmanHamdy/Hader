import 'package:file_picker/file_picker.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:hader_mobile/features/announcements/data/announcement_models.dart';
import 'package:hader_mobile/features/announcements/presentation/announcement_controller.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';
import 'package:intl/intl.dart';

class AdminAnnouncementsScreen extends ConsumerStatefulWidget {
  const AdminAnnouncementsScreen({super.key});

  @override
  ConsumerState<AdminAnnouncementsScreen> createState() =>
      _AdminAnnouncementsScreenState();
}

class _AdminAnnouncementsScreenState
    extends ConsumerState<AdminAnnouncementsScreen> {
  bool _initialized = false;

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    if (!_initialized) {
      _initialized = true;
      final l10n = AppLocalizations.of(context);
      Future.microtask(
        () => ref
            .read(announcementControllerProvider.notifier)
            .loadAdminAnnouncements(l10n),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final state = ref.watch(announcementControllerProvider);
    final notifier = ref.read(announcementControllerProvider.notifier);
    final theme = Theme.of(context);
    final fmt = DateFormat('yyyy-MM-dd HH:mm');

    return Scaffold(
      appBar: AppBar(title: Text(l10n.announcementsTitle)),
      floatingActionButton: FloatingActionButton.extended(
        onPressed: state.isActionBusy
            ? null
            : () => _openFormDialog(context, existing: null),
        icon: const Icon(Icons.add),
        label: Text(l10n.newAnnouncementButton),
      ),
      body: Builder(
        builder: (context) {
          if (state.isLoading && state.items.isEmpty) {
            return const Center(child: CircularProgressIndicator());
          }

          if (state.errorMessage != null && state.items.isEmpty) {
            return Center(
              child: Padding(
                padding: const EdgeInsets.all(24),
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Icon(
                      Icons.error_outline,
                      size: 48,
                      color: theme.colorScheme.error,
                    ),
                    const SizedBox(height: 12),
                    Text(
                      state.errorMessage!,
                      textAlign: TextAlign.center,
                      style: TextStyle(color: theme.colorScheme.error),
                    ),
                    const SizedBox(height: 12),
                    FilledButton.icon(
                      onPressed: () => notifier.loadAdminAnnouncements(l10n),
                      icon: const Icon(Icons.refresh),
                      label: Text(l10n.retryCheck),
                    ),
                  ],
                ),
              ),
            );
          }

          if (state.items.isEmpty) {
            return Center(
              child: Padding(
                padding: const EdgeInsets.all(24),
                child: Text(
                  l10n.noAnnouncementsFound,
                  style: theme.textTheme.titleMedium,
                ),
              ),
            );
          }

          return RefreshIndicator(
            onRefresh: () => notifier.loadAdminAnnouncements(l10n),
            child: ListView.separated(
              padding: const EdgeInsets.fromLTRB(16, 16, 16, 96),
              itemCount: state.items.length,
              separatorBuilder: (_, _) => const SizedBox(height: 10),
              itemBuilder: (context, index) {
                final item = state.items[index];
                return Card(
                  child: Padding(
                    padding: const EdgeInsets.all(14),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Row(
                          children: [
                            if (item.isPinned) ...[
                              Chip(
                                avatar: const Icon(Icons.push_pin, size: 15),
                                label: Text(l10n.pinnedBadge),
                                visualDensity: VisualDensity.compact,
                              ),
                              const SizedBox(width: 6),
                            ],
                            if (item.isExpired) ...[
                              Chip(
                                label: Text(l10n.expiredBadge),
                                backgroundColor:
                                    theme.colorScheme.errorContainer,
                                visualDensity: VisualDensity.compact,
                              ),
                              const SizedBox(width: 6),
                            ],
                            Expanded(
                              child: Text(
                                item.title,
                                style: theme.textTheme.titleMedium?.copyWith(
                                  fontWeight: FontWeight.bold,
                                ),
                              ),
                            ),
                            IconButton(
                              tooltip: l10n.editAnnouncementTitle,
                              icon: const Icon(Icons.edit_outlined),
                              onPressed: state.isActionBusy
                                  ? null
                                  : () => _openFormDialog(context, existing: item),
                            ),
                            IconButton(
                              tooltip: l10n.deleteAnnouncementButton,
                              icon: Icon(
                                Icons.delete_outline,
                                color: theme.colorScheme.error,
                              ),
                              onPressed: state.isActionBusy
                                  ? null
                                  : () => _confirmDelete(context, item.id),
                            ),
                          ],
                        ),
                        const SizedBox(height: 6),
                        Text(item.body),
                        const SizedBox(height: 8),
                        Wrap(
                          spacing: 12,
                          children: [
                            Text(
                              fmt.format(item.createdAtUtc.toLocal()),
                              style: theme.textTheme.bodySmall,
                            ),
                            if (item.expiresAtUtc != null)
                              Text(
                                '${l10n.expiryDateLabel}: ${DateFormat('yyyy-MM-dd').format(item.expiresAtUtc!.toLocal())}',
                                style: theme.textTheme.bodySmall,
                              ),
                            if (item.hasImage)
                              Row(
                                mainAxisSize: MainAxisSize.min,
                                children: [
                                  const Icon(Icons.image_outlined, size: 15),
                                  const SizedBox(width: 4),
                                  Text(
                                    item.imageFileName ?? 'image',
                                    style: theme.textTheme.bodySmall,
                                  ),
                                ],
                              ),
                          ],
                        ),
                      ],
                    ),
                  ),
                );
              },
            ),
          );
        },
      ),
    );
  }

  Future<void> _confirmDelete(BuildContext context, String id) async {
    final l10n = AppLocalizations.of(context);
    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(l10n.deleteAnnouncementButton),
        content: Text(l10n.deleteAnnouncementConfirm),
        actions: [
          TextButton(
            onPressed: () => Navigator.of(ctx).pop(false),
            child: Text(l10n.cancelLabel),
          ),
          FilledButton(
            onPressed: () => Navigator.of(ctx).pop(true),
            child: Text(l10n.deleteAnnouncementButton),
          ),
        ],
      ),
    );

    if (ok == true && context.mounted) {
      await ref
          .read(announcementControllerProvider.notifier)
          .deleteAnnouncement(id, l10n);
    }
  }

  Future<void> _openFormDialog(
    BuildContext context, {
    required AnnouncementItem? existing,
  }) async {
    await showDialog<void>(
      context: context,
      builder: (_) => _AnnouncementFormDialog(existing: existing),
    );
  }
}

class _AnnouncementFormDialog extends ConsumerStatefulWidget {
  final AnnouncementItem? existing;

  const _AnnouncementFormDialog({required this.existing});

  @override
  ConsumerState<_AnnouncementFormDialog> createState() =>
      _AnnouncementFormDialogState();
}

class _AnnouncementFormDialogState
    extends ConsumerState<_AnnouncementFormDialog> {
  final _formKey = GlobalKey<FormState>();
  late final TextEditingController _titleCtrl;
  late final TextEditingController _bodyCtrl;
  late bool _isPinned;
  DateTime? _expiresAtUtc;
  bool _removeImage = false;
  String? _pickedPath;
  String? _pickedName;

  @override
  void initState() {
    super.initState();
    _titleCtrl = TextEditingController(text: widget.existing?.title ?? '');
    _bodyCtrl = TextEditingController(text: widget.existing?.body ?? '');
    _isPinned = widget.existing?.isPinned ?? false;
    _expiresAtUtc = widget.existing?.expiresAtUtc;
  }

  @override
  void dispose() {
    _titleCtrl.dispose();
    _bodyCtrl.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final existing = widget.existing;

    return AlertDialog(
      title: Text(
        existing == null
            ? l10n.newAnnouncementButton
            : l10n.editAnnouncementTitle,
      ),
      content: SingleChildScrollView(
        child: Form(
          key: _formKey,
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              TextFormField(
                controller: _titleCtrl,
                decoration: InputDecoration(
                  labelText: l10n.announcementTitleLabel,
                ),
                validator: (v) => (v == null || v.trim().length < 2)
                    ? l10n.validationRequired
                    : null,
              ),
              const SizedBox(height: 12),
              TextFormField(
                controller: _bodyCtrl,
                maxLines: 4,
                decoration: InputDecoration(
                  labelText: l10n.announcementBodyLabel,
                ),
                validator: (v) => (v == null || v.trim().length < 2)
                    ? l10n.validationRequired
                    : null,
              ),
              const SizedBox(height: 8),
              SwitchListTile(
                contentPadding: EdgeInsets.zero,
                title: Text(l10n.pinAnnouncementLabel),
                value: _isPinned,
                onChanged: (v) => setState(() => _isPinned = v),
              ),
              Row(
                children: [
                  Expanded(
                    child: Text(
                      _expiresAtUtc == null
                          ? l10n.noExpiryLabel
                          : '${l10n.expiryDateLabel}: ${DateFormat('yyyy-MM-dd').format(_expiresAtUtc!.toLocal())}',
                      style: Theme.of(context).textTheme.bodySmall,
                    ),
                  ),
                  TextButton(
                    onPressed: () async {
                      final now = DateTime.now();
                      final picked = await showDatePicker(
                        context: context,
                        initialDate: now.add(const Duration(days: 7)),
                        firstDate: now.add(const Duration(days: 1)),
                        lastDate: now.add(const Duration(days: 365)),
                      );
                      if (picked != null && mounted) {
                        setState(() {
                          _expiresAtUtc = DateTime(
                            picked.year,
                            picked.month,
                            picked.day,
                            23,
                            59,
                          ).toUtc();
                        });
                      }
                    },
                    child: Text(l10n.expiryDateLabel),
                  ),
                  if (_expiresAtUtc != null)
                    IconButton(
                      tooltip: l10n.clearExpiryButton,
                      icon: const Icon(Icons.clear, size: 18),
                      onPressed: () => setState(() => _expiresAtUtc = null),
                    ),
                ],
              ),
              const SizedBox(height: 8),
              OutlinedButton.icon(
                onPressed: () async {
                  final res = await FilePicker.platform.pickFiles(
                    type: FileType.custom,
                    allowedExtensions: ['jpg', 'jpeg', 'png'],
                  );
                  final file = res?.files.firstOrNull;
                  if (file != null && file.path != null && mounted) {
                    setState(() {
                      _pickedPath = file.path;
                      _pickedName = file.name;
                      _removeImage = false;
                    });
                  }
                },
                icon: const Icon(Icons.image_outlined),
                label: Text(_pickedName ?? l10n.attachImageButton),
              ),
              if (existing?.hasImage == true && _pickedPath == null)
                CheckboxListTile(
                  contentPadding: EdgeInsets.zero,
                  title: Text(l10n.removeImageLabel),
                  value: _removeImage,
                  onChanged: (v) =>
                      setState(() => _removeImage = v ?? false),
                ),
            ],
          ),
        ),
      ),
      actions: [
        TextButton(
          onPressed: () => Navigator.of(context).pop(),
          child: Text(l10n.cancelLabel),
        ),
        FilledButton(
          onPressed: () async {
            if (!_formKey.currentState!.validate()) return;
            final notifier = ref.read(announcementControllerProvider.notifier);
            final bool ok;
            if (existing == null) {
              ok = await notifier.createAnnouncement(
                l10n: l10n,
                title: _titleCtrl.text,
                body: _bodyCtrl.text,
                isPinned: _isPinned,
                expiresAtUtc: _expiresAtUtc,
                imagePath: _pickedPath,
                imageFileName: _pickedName,
              );
            } else {
              ok = await notifier.updateAnnouncement(
                l10n: l10n,
                id: existing.id,
                title: _titleCtrl.text,
                body: _bodyCtrl.text,
                isPinned: _isPinned,
                expiresAtUtc: _expiresAtUtc,
                removeImage: _removeImage,
                imagePath: _pickedPath,
                imageFileName: _pickedName,
              );
            }
            if (ok && mounted) {
              Navigator.of(context).pop();
            }
          },
          child: Text(l10n.saveAnnouncementButton),
        ),
      ],
    );
  }
}

import 'dart:typed_data';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:hader_mobile/features/announcements/data/announcement_models.dart';
import 'package:hader_mobile/features/announcements/presentation/announcement_controller.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';
import 'package:intl/intl.dart';

class EmployeeAnnouncementsScreen extends ConsumerStatefulWidget {
  const EmployeeAnnouncementsScreen({super.key});

  @override
  ConsumerState<EmployeeAnnouncementsScreen> createState() =>
      _EmployeeAnnouncementsScreenState();
}

class _EmployeeAnnouncementsScreenState
    extends ConsumerState<EmployeeAnnouncementsScreen> {
  bool _initialized = false;
  final Map<String, Future<Uint8List>> _imageFutures = {};

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    if (!_initialized) {
      _initialized = true;
      final l10n = AppLocalizations.of(context);
      Future.microtask(
        () => ref
            .read(announcementControllerProvider.notifier)
            .loadEmployeeAnnouncements(l10n),
      );
    }
  }

  Future<Uint8List> _getImageFuture(String id) {
    return _imageFutures.putIfAbsent(
      id,
      () => ref.read(announcementControllerProvider.notifier).loadImageBytes(id),
    );
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final state = ref.watch(announcementControllerProvider);
    final notifier = ref.read(announcementControllerProvider.notifier);
    final theme = Theme.of(context);
    final fmt = DateFormat('yyyy-MM-dd HH:mm');

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.announcementsTitle),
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
                      onPressed: () => notifier.loadEmployeeAnnouncements(l10n),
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
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Icon(
                      Icons.campaign_outlined,
                      size: 56,
                      color: theme.colorScheme.outline,
                    ),
                    const SizedBox(height: 12),
                    Text(
                      l10n.noAnnouncementsFound,
                      textAlign: TextAlign.center,
                      style: theme.textTheme.titleMedium,
                    ),
                  ],
                ),
              ),
            );
          }

          return RefreshIndicator(
            onRefresh: () {
              _imageFutures.clear();
              return notifier.loadEmployeeAnnouncements(l10n);
            },
            child: ListView.separated(
              padding: const EdgeInsets.all(16),
              itemCount: state.items.length,
              separatorBuilder: (_, _) => const SizedBox(height: 12),
              itemBuilder: (context, index) {
                final item = state.items[index];
                return _AnnouncementCard(
                  item: item,
                  fmt: fmt,
                  l10n: l10n,
                  imageFuture: item.hasImage ? _getImageFuture(item.id) : null,
                  onMarkRead: item.isRead
                      ? null
                      : () => notifier.markRead(item.id, l10n),
                );
              },
            ),
          );
        },
      ),
    );
  }
}

class _AnnouncementCard extends StatelessWidget {
  final AnnouncementItem item;
  final DateFormat fmt;
  final AppLocalizations l10n;
  final Future<Uint8List>? imageFuture;
  final VoidCallback? onMarkRead;

  const _AnnouncementCard({
    required this.item,
    required this.fmt,
    required this.l10n,
    this.imageFuture,
    this.onMarkRead,
  });

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);

    return Card(
      color: item.isRead
          ? null
          : theme.colorScheme.primaryContainer.withValues(alpha: 0.25),
      child: InkWell(
        borderRadius: BorderRadius.circular(12),
        onTap: onMarkRead,
        child: Padding(
          padding: const EdgeInsets.all(16),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                children: [
                  if (item.isPinned) ...[
                    Chip(
                      avatar: const Icon(Icons.push_pin, size: 16),
                      label: Text(l10n.pinnedBadge),
                      visualDensity: VisualDensity.compact,
                    ),
                    const SizedBox(width: 8),
                  ],
                  Expanded(
                    child: Text(
                      item.title,
                      style: theme.textTheme.titleMedium?.copyWith(
                        fontWeight:
                            item.isRead ? FontWeight.w600 : FontWeight.bold,
                      ),
                    ),
                  ),
                  if (!item.isRead)
                    Icon(
                      Icons.circle,
                      size: 10,
                      color: theme.colorScheme.primary,
                    ),
                ],
              ),
              const SizedBox(height: 8),
              Text(item.body, style: theme.textTheme.bodyMedium),
              if (imageFuture != null) ...[
                const SizedBox(height: 12),
                ClipRRect(
                  borderRadius: BorderRadius.circular(10),
                  child: FutureBuilder<Uint8List>(
                    future: imageFuture,
                    builder: (context, snap) {
                      if (snap.connectionState == ConnectionState.waiting) {
                        return const SizedBox(
                          height: 120,
                          child: Center(child: CircularProgressIndicator()),
                        );
                      }
                      if (snap.hasData) {
                        return Image.memory(
                          snap.data!,
                          fit: BoxFit.cover,
                          width: double.infinity,
                          height: 180,
                        );
                      }
                      return const SizedBox.shrink();
                    },
                  ),
                ),
              ],
              const SizedBox(height: 10),
              Row(
                children: [
                  Expanded(
                    child: Text(
                      '${item.createdByName} · ${fmt.format(item.createdAtUtc.toLocal())}',
                      style: theme.textTheme.bodySmall?.copyWith(
                        color: theme.colorScheme.outline,
                      ),
                    ),
                  ),
                  if (!item.isRead && onMarkRead != null)
                    TextButton(
                      onPressed: onMarkRead,
                      child: Text(l10n.markAsReadButton),
                    ),
                ],
              ),
            ],
          ),
        ),
      ),
    );
  }
}

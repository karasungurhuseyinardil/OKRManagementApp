import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../l10n/app_localizations.dart';
import 'api/api_exception.dart';
import 'theme.dart';

/// The sentence to show for a failed call: the API's own when it gave one.
String apiErrorText(AppLocalizations l10n, Object error) {
  final failure = ApiException.from(error);
  if (failure.isNetwork) return l10n.errorNetwork;
  if (failure.isForbidden) return failure.message ?? l10n.forbidden;
  return failure.message ?? l10n.errorUnexpected;
}

/// A failed load, with a retry unless retrying cannot help.
class ErrorView extends StatelessWidget {
  const ErrorView({super.key, required this.error, required this.onRetry});

  final Object error;
  final VoidCallback onRetry;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final failure = ApiException.from(error);

    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 64, horizontal: 24),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          Icon(failure.isNetwork ? Icons.cloud_off : Icons.error_outline, size: 40, color: AppColors.textTertiary),
          const SizedBox(height: 12),
          Text(apiErrorText(l10n, error), textAlign: TextAlign.center, style: const TextStyle(color: AppColors.textSecondary)),
          if (!failure.isForbidden) ...[
            const SizedBox(height: 12),
            OutlinedButton(onPressed: onRetry, child: Text(l10n.retry)),
          ],
        ],
      ),
    );
  }
}

class LoadingView extends StatelessWidget {
  const LoadingView({super.key});

  @override
  Widget build(BuildContext context) =>
      const Padding(padding: EdgeInsets.only(top: 80), child: Center(child: CircularProgressIndicator()));
}

/// A centred line for an empty list, with room above it to pull to refresh.
class EmptyView extends StatelessWidget {
  const EmptyView({super.key, required this.icon, required this.text});

  final IconData icon;
  final String text;

  @override
  Widget build(BuildContext context) => Padding(
        padding: const EdgeInsets.symmetric(vertical: 80, horizontal: 24),
        child: Column(
          children: [
            Icon(icon, size: 40, color: AppColors.textMuted),
            const SizedBox(height: 12),
            Text(text, textAlign: TextAlign.center, style: const TextStyle(color: AppColors.textTertiary)),
          ],
        ),
      );
}

/// Progress as a plain bar in one colour. Health has its own badge; the bar
/// only says how far, so it does not colour by thresholds.
class ProgressTrack extends StatelessWidget {
  const ProgressTrack({super.key, required this.value, this.height = 6});

  final int value;
  final double height;

  @override
  Widget build(BuildContext context) {
    return ClipRRect(
      borderRadius: BorderRadius.circular(height / 2),
      child: LinearProgressIndicator(
        value: value.clamp(0, 100) / 100,
        minHeight: height,
        color: const Color(0xFF338CED),
        backgroundColor: const Color(0x14FFFFFF),
      ),
    );
  }
}

void showMessage(BuildContext context, String text) {
  ScaffoldMessenger.of(context)
    ..hideCurrentSnackBar()
    ..showSnackBar(SnackBar(content: Text(text), behavior: SnackBarBehavior.floating));
}

/// Pull-to-refresh around whatever state a list provider is in.
Widget asyncList<T>({
  required AsyncValue<List<T>> value,
  required Future<void> Function() onRefresh,
  required VoidCallback onRetry,
  required Widget empty,
  required Widget Function(T item) item,
  List<Widget> header = const [],
  EdgeInsets padding = const EdgeInsets.fromLTRB(16, 8, 16, 32),
}) {
  return RefreshIndicator(
    onRefresh: onRefresh,
    child: ListView(
      padding: padding,
      physics: const AlwaysScrollableScrollPhysics(),
      children: [
        ...header,
        ...switch (value) {
          AsyncData(:final value) when value.isEmpty => [empty],
          AsyncData(:final value) => [
              for (final entry in value) Padding(padding: const EdgeInsets.only(bottom: 10), child: item(entry)),
            ],
          AsyncError(:final error) => [ErrorView(error: error, onRetry: onRetry)],
          _ => [const LoadingView()],
        },
      ],
    ),
  );
}

/// Waits for a refresh without letting its error escape: the provider shows it.
Future<void> quietly(Future<Object?> future) => future.then((_) {}, onError: (_) {});

/// Asks before something that cannot be undone. True only on a clear yes.
Future<bool> confirmAction(
  BuildContext context, {
  required String title,
  String? body,
  required String action,
}) async {
  final l10n = AppLocalizations.of(context);
  final sure = await showDialog<bool>(
    context: context,
    builder: (context) => AlertDialog(
      title: Text(title),
      content: body == null ? null : Text(body),
      actions: [
        TextButton(onPressed: () => Navigator.pop(context, false), child: Text(l10n.cancel)),
        FilledButton(
          style: FilledButton.styleFrom(minimumSize: const Size(64, 40), backgroundColor: AppColors.danger),
          onPressed: () => Navigator.pop(context, true),
          child: Text(action),
        ),
      ],
    ),
  );
  return sure == true;
}

/// Runs an action that ends in the API's own sentence, and shows it, or the
/// error. True when the action went through.
Future<bool> runAction(BuildContext context, Future<String?> Function() action) async {
  final l10n = AppLocalizations.of(context);
  try {
    final message = await action();
    if (context.mounted && message != null) showMessage(context, message);
    return true;
  } catch (error) {
    if (context.mounted) showMessage(context, apiErrorText(l10n, error));
    return false;
  }
}

/// A small coloured label: a status, a role, a flag on a row.
class Tag extends StatelessWidget {
  const Tag({super.key, required this.text, this.color = AppColors.primary, this.icon});

  final String text;
  final Color color;
  final IconData? icon;

  @override
  Widget build(BuildContext context) => Container(
        padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
        decoration: BoxDecoration(
          color: color.withValues(alpha: 0.16),
          border: Border.all(color: color.withValues(alpha: 0.45)),
          borderRadius: BorderRadius.circular(999),
        ),
        child: Row(mainAxisSize: MainAxisSize.min, children: [
          if (icon != null) ...[Icon(icon, size: 13, color: color), const SizedBox(width: 4)],
          Text(text, style: const TextStyle(fontSize: 12, fontWeight: FontWeight.w600)),
        ]),
      );
}

/// A bottom-sheet form: a title, the fields, and a save button that waits.
class SheetForm extends StatelessWidget {
  const SheetForm({
    super.key,
    required this.formKey,
    required this.title,
    required this.busy,
    required this.onSave,
    required this.children,
  });

  final GlobalKey<FormState> formKey;
  final String title;
  final bool busy;
  final VoidCallback onSave;
  final List<Widget> children;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);

    return Padding(
      padding: EdgeInsets.only(bottom: MediaQuery.viewInsetsOf(context).bottom),
      child: SingleChildScrollView(
        padding: const EdgeInsets.fromLTRB(20, 0, 20, 24),
        child: Form(
          key: formKey,
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Text(title, style: const TextStyle(fontSize: 18, fontWeight: FontWeight.w700)),
              const SizedBox(height: 16),
              ...children,
              const SizedBox(height: 20),
              FilledButton(
                onPressed: busy ? null : onSave,
                child: busy
                    ? const SizedBox(
                        width: 20, height: 20, child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white))
                    : Text(l10n.save),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

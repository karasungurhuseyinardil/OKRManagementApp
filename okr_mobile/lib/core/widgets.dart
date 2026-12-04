import 'package:flutter/material.dart';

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

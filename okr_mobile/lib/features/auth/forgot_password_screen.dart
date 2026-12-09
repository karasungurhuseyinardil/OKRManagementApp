import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../core/api/api_exception.dart';
import '../../core/auth/auth_controller.dart';
import '../../core/theme.dart';
import '../../l10n/app_localizations.dart';
import '../../routes.dart';

/// Asks for a reset link by e-mail. The API answers the same whether or not
/// the address has an account, so this says the same too. The link opens the
/// web app's reset page, which works on the phone's browser.
class ForgotPasswordScreen extends ConsumerStatefulWidget {
  const ForgotPasswordScreen({super.key});

  @override
  ConsumerState<ForgotPasswordScreen> createState() => _ForgotPasswordScreenState();
}

class _ForgotPasswordScreenState extends ConsumerState<ForgotPasswordScreen> {
  final _form = GlobalKey<FormState>();
  final _email = TextEditingController();
  bool _busy = false;
  String? _sent;
  String? _error;

  @override
  void dispose() {
    _email.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    final l10n = AppLocalizations.of(context);
    if (!_form.currentState!.validate()) return;

    setState(() {
      _busy = true;
      _error = null;
    });

    try {
      final response =
          await ref.read(authDioProvider).post<dynamic>('Auth/forgot-password', data: {'email': _email.text.trim()});
      final body = response.data;
      if (mounted) {
        setState(() => _sent = body is Map && body['message'] is String ? body['message'] as String : l10n.resetLinkSent);
      }
    } catch (error) {
      final failure = ApiException.from(error);
      if (mounted) {
        setState(() => _error = failure.isNetwork ? l10n.errorNetwork : failure.message ?? l10n.errorUnexpected);
      }
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);

    Widget banner(String text, IconData icon, Color color) => Container(
          padding: const EdgeInsets.all(12),
          decoration: BoxDecoration(
            color: color.withValues(alpha: 0.12),
            border: Border.all(color: color.withValues(alpha: 0.4)),
            borderRadius: BorderRadius.circular(10),
          ),
          child: Row(children: [
            Icon(icon, size: 18, color: color),
            const SizedBox(width: 10),
            Expanded(child: Text(text, style: const TextStyle(fontSize: 13))),
          ]),
        );

    return Scaffold(
      appBar: AppBar(
        leading: BackButton(onPressed: () => context.go(Routes.login)),
      ),
      body: SafeArea(
        child: Center(
          child: SingleChildScrollView(
            padding: const EdgeInsets.all(24),
            child: ConstrainedBox(
              constraints: const BoxConstraints(maxWidth: 400),
              child: Form(
                key: _form,
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    const Icon(Icons.lock_reset, size: 48, color: AppColors.primary),
                    const SizedBox(height: 16),
                    Text(l10n.forgotPasswordTitle,
                        textAlign: TextAlign.center,
                        style: const TextStyle(fontSize: 22, fontWeight: FontWeight.w700)),
                    const SizedBox(height: 8),
                    Text(l10n.forgotPasswordIntro,
                        textAlign: TextAlign.center, style: const TextStyle(color: AppColors.textTertiary)),
                    const SizedBox(height: 28),
                    if (_sent != null) ...[
                      banner(_sent!, Icons.mark_email_read_outlined, AppColors.primary),
                      const SizedBox(height: 12),
                      Text(l10n.resetLinkHint,
                          textAlign: TextAlign.center,
                          style: const TextStyle(fontSize: 13, color: AppColors.textTertiary)),
                      const SizedBox(height: 24),
                      FilledButton(onPressed: () => context.go(Routes.login), child: Text(l10n.backToSignIn)),
                    ] else ...[
                      if (_error != null) ...[
                        banner(_error!, Icons.error_outline, AppColors.danger),
                        const SizedBox(height: 16),
                      ],
                      TextFormField(
                        controller: _email,
                        decoration: InputDecoration(labelText: l10n.email, prefixIcon: const Icon(Icons.mail_outline)),
                        keyboardType: TextInputType.emailAddress,
                        autofillHints: const [AutofillHints.email],
                        textInputAction: TextInputAction.done,
                        enabled: !_busy,
                        onFieldSubmitted: (_) => _submit(),
                        validator: (value) {
                          final text = value?.trim() ?? '';
                          if (text.isEmpty) return l10n.fieldRequired;
                          if (!text.contains('@')) return l10n.emailInvalid;
                          return null;
                        },
                      ),
                      const SizedBox(height: 24),
                      FilledButton(
                        onPressed: _busy ? null : _submit,
                        child: _busy
                            ? const SizedBox(
                                width: 20, height: 20, child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white))
                            : Text(l10n.sendResetLink),
                      ),
                      TextButton(onPressed: () => context.go(Routes.login), child: Text(l10n.backToSignIn)),
                    ],
                  ],
                ),
              ),
            ),
          ),
        ),
      ),
    );
  }
}

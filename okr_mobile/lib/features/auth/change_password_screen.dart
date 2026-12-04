import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/api/api_exception.dart';
import '../../core/auth/auth_controller.dart';
import '../../core/theme.dart';
import '../../l10n/app_localizations.dart';

/// Where an account on an administrator-set password lands. The API refuses
/// everything else until the password changes, so this is the only way on.
class ChangePasswordScreen extends ConsumerStatefulWidget {
  const ChangePasswordScreen({super.key});

  @override
  ConsumerState<ChangePasswordScreen> createState() => _ChangePasswordScreenState();
}

class _ChangePasswordScreenState extends ConsumerState<ChangePasswordScreen> {
  final _form = GlobalKey<FormState>();
  final _current = TextEditingController();
  final _next = TextEditingController();
  final _confirm = TextEditingController();
  bool _busy = false;
  String? _error;

  @override
  void dispose() {
    _current.dispose();
    _next.dispose();
    _confirm.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    final l10n = AppLocalizations.of(context);
    if (!_form.currentState!.validate()) {
      return;
    }

    setState(() {
      _busy = true;
      _error = null;
    });

    try {
      // Success signs the user out; the router takes them to sign in again.
      await ref.read(authProvider.notifier).changePassword(_current.text, _next.text);
    } on ApiException catch (error) {
      if (mounted) {
        setState(() => _error = error.isNetwork ? l10n.errorNetwork : error.message ?? l10n.errorUnexpected);
      }
    } finally {
      if (mounted) {
        setState(() => _busy = false);
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    String? required(String? value) => (value ?? '').isEmpty ? l10n.fieldRequired : null;

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.changePasswordTitle),
        actions: [
          TextButton(
            onPressed: _busy ? null : () => ref.read(authProvider.notifier).logout(),
            child: Text(l10n.signOut),
          ),
        ],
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
                    Text(l10n.changePasswordIntro, style: const TextStyle(color: AppColors.textSecondary)),
                    const SizedBox(height: 24),
                    if (_error != null) ...[
                      Text(_error!, style: const TextStyle(color: AppColors.danger)),
                      const SizedBox(height: 16),
                    ],
                    TextFormField(
                      controller: _current,
                      obscureText: true,
                      enabled: !_busy,
                      autofillHints: const [AutofillHints.password],
                      decoration: InputDecoration(labelText: l10n.currentPassword),
                      validator: required,
                    ),
                    const SizedBox(height: 12),
                    TextFormField(
                      controller: _next,
                      obscureText: true,
                      enabled: !_busy,
                      autofillHints: const [AutofillHints.newPassword],
                      decoration: InputDecoration(labelText: l10n.newPassword),
                      validator: required,
                    ),
                    const SizedBox(height: 12),
                    TextFormField(
                      controller: _confirm,
                      obscureText: true,
                      enabled: !_busy,
                      decoration: InputDecoration(labelText: l10n.confirmPassword),
                      onFieldSubmitted: (_) => _submit(),
                      validator: (value) =>
                          required(value) ?? (value != _next.text ? l10n.passwordsDontMatch : null),
                    ),
                    const SizedBox(height: 24),
                    FilledButton(
                      onPressed: _busy ? null : _submit,
                      child: _busy
                          ? const SizedBox(
                              width: 20, height: 20, child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white))
                          : Text(l10n.save),
                    ),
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

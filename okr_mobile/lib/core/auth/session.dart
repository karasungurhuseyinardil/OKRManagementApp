import 'dart:convert';

/// Who is signed in, read from the access token's claims.
///
/// The API issues identity claims under their long WS-* names and a claim that
/// repeats (roles, permissions) as a list, or as a string when there is one.
class Session {
  const Session({
    required this.userId,
    required this.firstName,
    required this.lastName,
    required this.email,
    required this.roles,
    required this.permissions,
    required this.isDepartmentManager,
    required this.mustChangePassword,
  });

  final int userId;
  final String firstName;
  final String lastName;
  final String email;
  final Set<String> roles;
  final Set<String> permissions;
  final bool isDepartmentManager;
  final bool mustChangePassword;

  String get displayName => '$firstName $lastName'.trim();

  bool get isAdmin => roles.any((role) => role.toLowerCase() == 'admin');

  bool can(String permission) => isAdmin || permissions.contains(permission);

  static const _ns = 'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/';
  static const _role = 'http://schemas.microsoft.com/ws/2008/06/identity/claims/role';

  /// Reads a JWT's payload. Throws [FormatException] on anything that is not
  /// a three-part token with a JSON payload.
  factory Session.fromToken(String token) {
    final parts = token.split('.');
    if (parts.length != 3) {
      throw const FormatException('Not a JWT');
    }

    final payload = jsonDecode(utf8.decode(base64Url.decode(base64Url.normalize(parts[1]))));
    if (payload is! Map<String, dynamic>) {
      throw const FormatException('JWT payload is not an object');
    }

    return Session.fromClaims(payload);
  }

  factory Session.fromClaims(Map<String, dynamic> claims) {
    String text(String key) => (claims[key] ?? '').toString();

    return Session(
      userId: int.tryParse(text('${_ns}nameidentifier')) ?? 0,
      firstName: text('${_ns}name'),
      lastName: text('${_ns}surname'),
      email: text('${_ns}emailaddress'),
      roles: _many(claims[_role]),
      permissions: _many(claims['permission']),
      isDepartmentManager: text('is_department_manager') == 'true',
      mustChangePassword: text('must_change_password') == 'true',
    );
  }

  static Set<String> _many(Object? value) => switch (value) {
        null => <String>{},
        List<dynamic> list => list.map((item) => item.toString()).toSet(),
        _ => {value.toString()},
      };
}

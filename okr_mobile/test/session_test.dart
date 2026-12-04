import 'package:flutter_test/flutter_test.dart';
import 'package:okr_mobile/core/auth/session.dart';

import 'support.dart';

void main() {
  const ns = 'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/';
  const role = 'http://schemas.microsoft.com/ws/2008/06/identity/claims/role';

  test('reads the claims the API issues', () {
    final session = Session.fromToken(fakeToken({
      '${ns}nameidentifier': '3',
      '${ns}name': 'Jane',
      '${ns}surname': 'Doe',
      '${ns}emailaddress': 'jane@example.com',
      'is_department_manager': 'false',
      'must_change_password': 'true',
      role: ['User', 'Viewer'],
      'permission': ['TeamOKRs.View', 'Reports.View'],
    }));

    expect(session.userId, 3);
    expect(session.displayName, 'Jane Doe');
    expect(session.roles, {'User', 'Viewer'});
    expect(session.can('Reports.View'), isTrue);
    expect(session.can('Users.Edit'), isFalse);
    expect(session.isDepartmentManager, isFalse);
    expect(session.mustChangePassword, isTrue);
  });

  test('a claim that occurs once arrives as a string, not a list', () {
    final session = Session.fromToken(fakeToken({role: 'Admin', 'permission': 'Users.View'}));

    expect(session.roles, {'Admin'});
    expect(session.permissions, {'Users.View'});
    expect(session.isAdmin, isTrue);
    expect(session.can('Anything.At.All'), isTrue, reason: 'admin may do everything, as on the server');
  });

  test('refuses something that is not a JWT', () {
    expect(() => Session.fromToken('not-a-token'), throwsFormatException);
  });
}

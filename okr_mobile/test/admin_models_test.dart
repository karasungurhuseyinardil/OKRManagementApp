import 'package:flutter_test/flutter_test.dart';
import 'package:okr_mobile/features/admin/admin_models.dart';
import 'package:okr_mobile/features/company/company_models.dart';
import 'package:okr_mobile/features/okrs/okr_models.dart';

void main() {
  test('a page of users carries its count and each user their ids', () {
    final page = PageOf.fromJson({
      'items': [
        {
          'id': 4,
          'firstName': 'Ada',
          'lastName': 'Lovelace',
          'emailAddress': 'ada@example.com',
          'departmentId': 2,
          'departmentName': 'R&D',
          'managerId': 1,
          'managerName': 'Grace Hopper',
          'isActive': true,
          'role': ['Manager'],
        },
        {
          'id': 5,
          'firstName': 'Solo',
          'lastName': 'Worker',
          'managerId': null,
          'managerName': 'Menajeri yok',
          'role': ['Admin'],
        },
      ],
      'page': 1,
      'totalCount': 30,
    }, AdminUser.fromJson);

    expect(page.totalCount, 30);
    final ada = page.items.first;
    expect(ada.name, 'Ada Lovelace');
    expect(ada.departmentId, 2);
    expect(ada.managerId, 1);
    expect(ada.managerName, 'Grace Hopper');
    expect(ada.isAdmin, isFalse);

    // The API's placeholder text for "no manager" is not a name.
    final solo = page.items.last;
    expect(solo.managerName, isNull);
    expect(solo.isAdmin, isTrue);
  });

  test('an odd page body reads as empty instead of failing', () {
    final page = PageOf.fromJson('nope', AdminUser.fromJson);
    expect(page.items, isEmpty);
    expect(page.totalCount, 0);
  });

  test('the permission matrix offers Reports, which the seeded roles hold', () {
    expect(permissionModules['Reports'], ['View']);
    expect(permissionModules.keys, containsAll(['Users', 'Roles', 'Departments', 'Periods', 'AuditLogs']));
  });

  test('a company objective rounds its decimal progress', () {
    final objective = CompanyObjective.fromJson({
      'id': 1,
      'title': 'Grow',
      'weight': 40,
      'progress': 66.6,
      'statusId': 2,
      'isProgressDerived': true,
    });
    expect(objective.progress, 67);
    expect(objective.status, ObjectiveStatus.completed);
    expect(objective.isProgressDerived, isTrue);

    final detail = CompanyObjectiveDetail.fromJson({
      'id': 1,
      'title': 'Grow',
      'okrObjectives': [
        {'id': 9, 'title': 'Sales', 'progress': 12.4, 'createdByUserName': 'Ada', 'keyResults': [{}, {}]},
      ],
    });
    expect(detail.objectives.single.progress, 12);
    expect(detail.objectives.single.owner, 'Ada');
    expect(detail.objectives.single.keyResultCount, 2);
  });

  test('a department carries who runs it, or nobody', () {
    final run = Department.fromJson({'id': 2, 'name': 'R&D', 'departmentManagerId': 4, 'departmentManagerName': 'Ada'});
    final unrun = Department.fromJson({'id': 3, 'name': 'Sales', 'departmentManagerId': null});

    expect((run.managerId, run.managerName), (4, 'Ada'));
    expect((unrun.managerId, unrun.managerName), (null, null));
  });

  test('a user carries their company and where their invitation stands', () {
    AdminUser user(Object? status) =>
        AdminUser.fromJson({'id': 1, 'companyName': 'Acme', 'inviteStatus': status, 'role': <String>[]});

    expect(user('pending').companyName, 'Acme');
    expect(
      [for (final status in ['pending', 'sent', 'failed', null, 'unknown']) user(status).inviteStatus],
      [InviteStatus.pending, InviteStatus.sent, InviteStatus.failed, InviteStatus.none, InviteStatus.none],
    );
  });
}

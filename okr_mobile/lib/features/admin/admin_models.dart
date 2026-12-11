import '../../core/api/json.dart';

/// One page of a paged list, with what the next request needs.
class PageOf<T> {
  const PageOf({required this.items, required this.page, required this.totalCount});

  final List<T> items;
  final int page;
  final int totalCount;

  factory PageOf.fromJson(Object? body, T Function(Map<String, dynamic>) item) {
    final map = body is Map<String, dynamic> ? body : const <String, dynamic>{};
    return PageOf(
      items: asList(map['items']).map(item).toList(),
      page: asInt(map['page']),
      totalCount: asInt(map['totalCount']),
    );
  }
}

/// Where the e-mail inviting a user to choose their password stands.
enum InviteStatus {
  /// Never invited, or invited before invitations were kept.
  none,

  /// Waiting for the day's mail allowance or a retry.
  pending,
  sent,

  /// Gave up after several tries; an admin can send it again.
  failed;

  static InviteStatus from(Object? value) => switch (value) {
        'pending' => pending,
        'sent' => sent,
        'failed' => failed,
        _ => none,
      };
}

class AdminUser {
  const AdminUser({
    required this.id,
    required this.firstName,
    required this.lastName,
    required this.email,
    required this.departmentId,
    required this.departmentName,
    required this.managerId,
    required this.managerName,
    required this.isActive,
    required this.roles,
    this.companyName = '',
    this.inviteStatus = InviteStatus.none,
  });

  final int id;
  final String firstName;
  final String lastName;
  final String email;
  final int? departmentId;
  final String departmentName;
  final int? managerId;

  /// Null when there is no manager; the API writes a placeholder then.
  final String? managerName;
  final bool isActive;
  final List<String> roles;

  /// Only told apart in an administrator's list of every company.
  final String companyName;
  final InviteStatus inviteStatus;

  String get name => '$firstName $lastName'.trim();

  bool get isAdmin => roles.any((role) => role.toLowerCase() == 'admin');

  factory AdminUser.fromJson(Map<String, dynamic> json) {
    final managerId = asIntOrNull(json['managerId']);
    return AdminUser(
      id: asInt(json['id']),
      firstName: asText(json['firstName']),
      lastName: asText(json['lastName']),
      email: asText(json['emailAddress']),
      departmentId: asIntOrNull(json['departmentId']),
      departmentName: asText(json['departmentName']),
      managerId: managerId,
      managerName: managerId == null ? null : asText(json['managerName']),
      isActive: asBool(json['isActive']),
      roles: (json['role'] is List ? json['role'] as List : const []).map((r) => r.toString()).toList(),
      companyName: asText(json['companyName']),
      inviteStatus: InviteStatus.from(json['inviteStatus']),
    );
  }
}

class Role {
  const Role({required this.id, required this.name, required this.permissions});

  final int id;
  final String name;
  final Set<String> permissions;

  factory Role.fromJson(Map<String, dynamic> json) => Role(
        id: asInt(json['id']),
        name: asText(json['name']),
        permissions: (json['permissions'] is List ? json['permissions'] as List : const [])
            .map((p) => p.toString())
            .toSet(),
      );
}

/// The permission matrix: each module and the actions it has. Must match the
/// API's AppPermissions, like the web's matrix.
const permissionModules = <String, List<String>>{
  'Users': ['View', 'Add', 'Edit', 'Delete'],
  'Roles': ['View', 'Add', 'Edit', 'Delete'],
  'Departments': ['View', 'Add', 'Edit', 'Delete'],
  'CompanyOKRs': ['View', 'Add', 'Edit', 'Delete'],
  'TeamOKRs': ['View', 'Add', 'Edit', 'Delete'],
  'Periods': ['View', 'Add', 'Edit', 'Delete'],
  'AuditLogs': ['View'],
  'OrganizationTree': ['View'],
  'Reports': ['View'],
};

class Department {
  const Department({required this.id, required this.name, this.managerId, this.managerName});

  final int id;
  final String name;

  /// Who runs the department and sets its objectives; null when nobody does.
  final int? managerId;
  final String? managerName;

  factory Department.fromJson(Map<String, dynamic> json) {
    final managerId = asIntOrNull(json['departmentManagerId']);
    final managerName = asText(json['departmentManagerName']);
    return Department(
      id: asInt(json['id']),
      name: asText(json['name']),
      managerId: managerId,
      managerName: managerId == null ? null : (managerName.isEmpty ? '#$managerId' : managerName),
    );
  }
}

/// A company using the system; its people and OKRs are invisible to the others.
class Company {
  const Company({
    required this.id,
    required this.name,
    required this.isActive,
    required this.userCount,
    required this.departmentCount,
  });

  /// Created by the first migration; it holds the administrator account and
  /// cannot be switched off.
  static const defaultId = 1;

  final int id;
  final String name;
  final bool isActive;
  final int userCount;
  final int departmentCount;

  factory Company.fromJson(Map<String, dynamic> json) => Company(
        id: asInt(json['id']),
        name: asText(json['name']),
        isActive: asBool(json['isActive']),
        userCount: asInt(json['userCount']),
        departmentCount: asInt(json['departmentCount']),
      );
}

class AuditEntry {
  const AuditEntry({required this.id, required this.actor, required this.summary, required this.date});

  final int id;
  final String? actor;
  final String summary;
  final DateTime date;

  factory AuditEntry.fromJson(Map<String, dynamic> json) {
    final actor = asText(json['actorEmail']);
    return AuditEntry(
      id: asInt(json['id']),
      actor: actor.isEmpty ? null : actor,
      summary: asText(json['summary']),
      date: asDate(json['createdDate']),
    );
  }
}

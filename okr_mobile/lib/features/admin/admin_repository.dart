import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/api/api_exception.dart';
import '../../core/api/json.dart';
import '../../core/auth/auth_controller.dart';
import 'admin_models.dart';

/// The admin area's calls. Each throws [ApiException]; a change returns the
/// API's own sentence for the confirmation.
class AdminRepository {
  AdminRepository(this._dio);

  final Dio _dio;

  static const pageSize = 25;

  Future<T> _call<T>(Future<T> Function() body) async {
    try {
      return await body();
    } catch (error) {
      throw ApiException.from(error);
    }
  }

  static String? _message(Object? body) => body is Map && body['message'] is String ? body['message'] as String : null;

  Future<String?> _send(Future<Response<dynamic>> Function() request) =>
      _call(() async => _message((await request()).data));

  static String _date(DateTime date) =>
      '${date.year.toString().padLeft(4, '0')}-${date.month.toString().padLeft(2, '0')}-${date.day.toString().padLeft(2, '0')}';

  // Users

  Future<PageOf<AdminUser>> users({String? search, int page = 1, int size = pageSize}) => _call(() async {
        final response = await _dio.get<dynamic>('User/all', queryParameters: {
          if (search != null && search.trim().isNotEmpty) 'search': search.trim(),
          'page': page,
          'pageSize': size,
        });
        return PageOf.fromJson(unwrap(response.data), AdminUser.fromJson);
      });

  Future<String?> createUser({
    required String firstName,
    required String lastName,
    required String email,
    required String password,
    required int? departmentId,
    required int? managerId,
    required int roleId,
  }) =>
      _send(() => _dio.post<dynamic>('User/create', data: {
            'firstName': firstName,
            'lastName': lastName,
            'emailAddress': email,
            'password': password,
            'departmentID': departmentId,
            'managerID': managerId,
            'roleId': roleId,
          }));

  /// Only what is given changes. A [managerId] of 0 removes the manager.
  Future<String?> updateUser(
    int id, {
    String? firstName,
    String? lastName,
    String? email,
    int? departmentId,
    int? managerId,
    bool? isActive,
    int? roleId,
  }) =>
      _send(() => _dio.put<dynamic>('User/$id', data: {
            'firstName': ?firstName,
            'lastName': ?lastName,
            'emailAddress': ?email,
            'departmentID': ?departmentId,
            'managerID': ?managerId,
            'isActive': ?isActive,
            'roleId': ?roleId,
          }));

  /// The temporary password, shown once for the admin to pass on.
  Future<String> resetPassword(int id) => _call(() async {
        final response = await _dio.post<dynamic>('User/$id/reset-password');
        return asText(unwrap(response.data));
      });

  /// E-mails the user a fresh link to choose their password; sent in the
  /// background within the day's mail allowance.
  Future<String?> inviteUser(int id) => _send(() => _dio.post<dynamic>('User/$id/invite'));

  Future<String?> deleteUser(int id) => _send(() => _dio.delete<dynamic>('User/$id'));

  // Roles

  Future<List<Role>> roles() => _call(() async {
        final response = await _dio.get<dynamic>('Role');
        return asList(unwrap(response.data)).map(Role.fromJson).toList();
      });

  Future<String?> saveRole({int? id, required String name, required Set<String> permissions}) {
    final data = {'id': id ?? 0, 'name': name, 'permissions': permissions.toList()..sort()};
    return _send(() => id == null ? _dio.post<dynamic>('Role', data: data) : _dio.put<dynamic>('Role/$id', data: data));
  }

  Future<String?> deleteRole(int id) => _send(() => _dio.delete<dynamic>('Role/$id'));

  // Departments

  Future<List<Department>> departments() => _call(() async {
        final response = await _dio.get<dynamic>('Department');
        final list = asList(unwrap(response.data)).map(Department.fromJson).toList();
        list.sort((a, b) => a.name.toLowerCase().compareTo(b.name.toLowerCase()));
        return list;
      });

  Future<String?> saveDepartment({int? id, required String name}) {
    final data = {'id': id ?? 0, 'name': name};
    return _send(
        () => id == null ? _dio.post<dynamic>('Department', data: data) : _dio.put<dynamic>('Department/$id', data: data));
  }

  /// Names who runs the department, or with null, that nobody does. The answer
  /// says when the person still lacks the Manager role.
  Future<String?> setDepartmentManager(int id, int? userId) =>
      _send(() => _dio.put<dynamic>('Department/$id/manager', data: {'userId': userId}));

  Future<String?> deleteDepartment(int id) => _send(() => _dio.delete<dynamic>('Department/$id'));

  // Periods

  Future<String?> createPeriod({
    required String name,
    required DateTime start,
    required DateTime end,
    required bool isCurrent,
  }) =>
      _send(() => _dio.post<dynamic>('Period', data: {
            'name': name,
            'startDate': _date(start),
            'endDate': _date(end),
            'isCurrent': isCurrent,
          }));

  Future<String?> updatePeriod(int id, {required String name, required DateTime start, required DateTime end}) =>
      _send(() => _dio.put<dynamic>('Period/$id', data: {
            'name': name,
            'startDate': _date(start),
            'endDate': _date(end),
          }));

  Future<String?> setCurrentPeriod(int id) => _send(() => _dio.post<dynamic>('Period/$id/current'));

  Future<String?> closePeriod(int id) => _send(() => _dio.post<dynamic>('Period/$id/close'));

  Future<String?> reopenPeriod(int id) => _send(() => _dio.post<dynamic>('Period/$id/reopen'));

  Future<String?> deletePeriod(int id) => _send(() => _dio.delete<dynamic>('Period/$id'));

  // Companies

  Future<List<Company>> companies() => _call(() async {
        final response = await _dio.get<dynamic>('Company');
        final list = asList(unwrap(response.data)).map(Company.fromJson).toList();
        list.sort((a, b) => a.name.toLowerCase().compareTo(b.name.toLowerCase()));
        return list;
      });

  Future<String?> createCompany(String name) => _send(() => _dio.post<dynamic>('Company', data: {'name': name}));

  /// Only what is given changes.
  Future<String?> updateCompany(int id, {String? name, bool? isActive}) =>
      _send(() => _dio.put<dynamic>('Company/$id', data: {'name': ?name, 'isActive': ?isActive}));

  // Audit log

  Future<PageOf<AuditEntry>> auditLog({String? search, int page = 1}) => _call(() async {
        final response = await _dio.get<dynamic>('AuditLog', queryParameters: {
          if (search != null && search.trim().isNotEmpty) 'search': search.trim(),
          'page': page,
          'pageSize': pageSize,
        });
        return PageOf.fromJson(unwrap(response.data), AuditEntry.fromJson);
      });
}

final adminRepositoryProvider = Provider<AdminRepository>((ref) => AdminRepository(ref.watch(apiDioProvider)));

final rolesProvider = FutureProvider.autoDispose<List<Role>>((ref) => ref.watch(adminRepositoryProvider).roles());

final departmentsProvider =
    FutureProvider.autoDispose<List<Department>>((ref) => ref.watch(adminRepositoryProvider).departments());

final companiesProvider =
    FutureProvider.autoDispose<List<Company>>((ref) => ref.watch(adminRepositoryProvider).companies());

import 'dart:async';

import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/api/api_exception.dart';
import '../../core/api/json.dart';
import '../../core/auth/auth_controller.dart';

/// A key result someone offered this user to take on.
class Suggestion {
  const Suggestion({required this.id, required this.sender, required this.keyResultTitle});

  final int id;
  final String sender;
  final String keyResultTitle;

  factory Suggestion.fromJson(Map<String, dynamic> json) => Suggestion(
        id: asInt(json['suggestionId']),
        sender: asText(json['senderFullName']),
        keyResultTitle: asText(json['keyResultTitle']),
      );
}

class AppNotification {
  const AppNotification({
    required this.id,
    required this.message,
    required this.link,
    required this.isRead,
    required this.createdDate,
  });

  final int id;

  /// Already worded by the API in the language the request asked for.
  final String message;
  final String? link;
  final bool isRead;
  final DateTime createdDate;

  factory AppNotification.fromJson(Map<String, dynamic> json) {
    final link = asText(json['link']);
    return AppNotification(
      id: asInt(json['id']),
      message: asText(json['message']),
      link: link.isEmpty ? null : link,
      isRead: asBool(json['isRead']),
      createdDate: asDate(json['createdDate']),
    );
  }
}

class TeamMember {
  const TeamMember({required this.id, required this.name, required this.department});

  final int id;
  final String name;
  final String? department;

  factory TeamMember.fromJson(Map<String, dynamic> json) {
    final department = asText(json['departmentName']);
    return TeamMember(
      id: asInt(json['id']),
      name: '${asText(json['firstName'])} ${asText(json['lastName'])}'.trim(),
      department: department.isEmpty ? null : department,
    );
  }
}

/// Suggestions, notifications and the team: the parts of the app that are
/// about other people. Each call throws [ApiException]; actions return the
/// API's own sentence for a confirmation.
class InboxRepository {
  InboxRepository(this._dio);

  final Dio _dio;

  Future<T> _call<T>(Future<T> Function() body) async {
    try {
      return await body();
    } catch (error) {
      throw ApiException.from(error);
    }
  }

  static String? _message(Object? body) => body is Map && body['message'] is String ? body['message'] as String : null;

  Future<List<Suggestion>> suggestions(int userId) => _call(() async {
        final response = await _dio.get<dynamic>('Suggestion/$userId');
        return asList(unwrap(response.data)).map(Suggestion.fromJson).toList();
      });

  Future<String?> approve(int suggestionId) =>
      _call(() async => _message((await _dio.post<dynamic>('Suggestion/approve/$suggestionId')).data));

  Future<String?> decline(int suggestionId) =>
      _call(() async => _message((await _dio.delete<dynamic>('Suggestion/$suggestionId')).data));

  Future<List<AppNotification>> notifications() => _call(() async {
        final response = await _dio.get<dynamic>('Notification', queryParameters: {'take': 50});
        return asList(unwrap(response.data)).map(AppNotification.fromJson).toList();
      });

  Future<int> unreadCount() => _call(() async => asInt(unwrap((await _dio.get<dynamic>('Notification/unread-count')).data)));

  Future<void> markRead(int id) => _call(() => _dio.post<dynamic>('Notification/$id/read'));

  Future<void> markAllRead() => _call(() => _dio.post<dynamic>('Notification/read-all'));

  Future<List<TeamMember>> subordinates(int userId) => _call(() async {
        final response = await _dio.get<dynamic>('User/subordinates/$userId');
        return asList(unwrap(response.data)).map(TeamMember.fromJson).toList();
      });
}

final inboxRepositoryProvider = Provider<InboxRepository>((ref) => InboxRepository(ref.watch(apiDioProvider)));

/// The signed-in user's id, or null while signing out: screens still on the
/// stack rebuild then, and must not ask the API about nobody.
int? _signedInUserId(Ref ref) {
  final auth = ref.watch(authProvider);
  return auth is SignedIn ? auth.session.userId : null;
}

final suggestionsProvider = FutureProvider.autoDispose<List<Suggestion>>((ref) async {
  final userId = _signedInUserId(ref);
  return userId == null ? const [] : ref.watch(inboxRepositoryProvider).suggestions(userId);
});

final notificationsProvider = FutureProvider.autoDispose<List<AppNotification>>(
  (ref) => ref.watch(inboxRepositoryProvider).notifications(),
);

/// How often the badge asks. Polling until push notifications arrive.
const unreadPollInterval = Duration(seconds: 60);

/// The unread badge. Refreshes itself on a timer while anything shows it.
final unreadCountProvider = FutureProvider.autoDispose<int>((ref) {
  final timer = Timer(unreadPollInterval, ref.invalidateSelf);
  ref.onDispose(timer.cancel);
  return ref.watch(inboxRepositoryProvider).unreadCount();
});

final teamProvider = FutureProvider.autoDispose<List<TeamMember>>((ref) async {
  final userId = _signedInUserId(ref);
  return userId == null ? const [] : ref.watch(inboxRepositoryProvider).subordinates(userId);
});

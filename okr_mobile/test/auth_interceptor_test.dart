import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:okr_mobile/core/api/auth_interceptor.dart';
import 'package:okr_mobile/core/company_scope.dart';

import 'support.dart';

void main() {
  late Dio dio;
  late FakeAdapter adapter;
  late String? token;
  late int refreshCalls;
  late bool refreshSucceeds;

  setUp(() {
    token = 'old';
    refreshCalls = 0;
    refreshSucceeds = true;

    dio = Dio(BaseOptions(baseUrl: 'http://api.test/api/'));
    // The API accepts only the new token.
    adapter = FakeAdapter((options) => options.headers['Authorization'] == 'Bearer new'
        ? json(200, {'ok': options.path})
        : json(401, {'message': 'expired'}));
    dio.httpClientAdapter = adapter;
    dio.interceptors.add(AuthInterceptor(
      dio,
      accessToken: () => token,
      language: () => 'tr',
      refresh: () async {
        refreshCalls++;
        await Future<void>.delayed(const Duration(milliseconds: 20));
        if (refreshSucceeds) token = 'new';
        return refreshSucceeds;
      },
    ));
  });

  test('signs requests and says which language it wants', () async {
    token = 'new';
    await dio.get<dynamic>('Dashboard/summary');

    expect(adapter.requests.single.headers['Authorization'], 'Bearer new');
    expect(adapter.requests.single.headers['Accept-Language'], 'tr');
  });

  test('concurrent 401s spend the refresh token once, then all replay', () async {
    final responses = await Future.wait([
      dio.get<dynamic>('Dashboard/summary'),
      dio.get<dynamic>('Dashboard/trend'),
      dio.get<dynamic>('Dashboard/attention'),
    ]);

    expect(refreshCalls, 1);
    expect(responses.map((r) => r.statusCode), everyElement(200));
    expect(responses.map((r) => r.data['ok']), ['Dashboard/summary', 'Dashboard/trend', 'Dashboard/attention']);
  });

  test('a request sent with a token already replaced replays without refreshing', () async {
    // The first request fails with "old" while another caller has already
    // swapped in a new token.
    adapter = FakeAdapter((options) {
      if (options.headers['Authorization'] == 'Bearer old') {
        token = 'new';
        return json(401, {});
      }
      return json(200, {'ok': true});
    });
    dio.httpClientAdapter = adapter;

    final response = await dio.get<dynamic>('Dashboard/summary');

    expect(response.statusCode, 200);
    expect(refreshCalls, 0);
  });

  test('when the refresh is refused the 401 reaches the caller', () async {
    refreshSucceeds = false;

    await expectLater(
      dio.get<dynamic>('Dashboard/summary'),
      throwsA(isA<DioException>().having((e) => e.response?.statusCode, 'status', 401)),
    );
    expect(refreshCalls, 1);
  });

  test('a replay that still gets 401 does not loop', () async {
    adapter = FakeAdapter((_) => json(401, {}));
    dio.httpClientAdapter = adapter;

    await expectLater(dio.get<dynamic>('Dashboard/summary'), throwsA(isA<DioException>()));
    expect(refreshCalls, 1);
    expect(adapter.requests, hasLength(2));
  });

  test('other failures pass straight through', () async {
    token = 'new';
    adapter = FakeAdapter((_) => json(403, {'message': 'no'}));
    dio.httpClientAdapter = adapter;

    await expectLater(
      dio.get<dynamic>('Dashboard/summary'),
      throwsA(isA<DioException>().having((e) => e.response?.statusCode, 'status', 403)),
    );
    expect(refreshCalls, 0);
  });

  group('company scope', () {
    Future<RequestOptions> send(int? company) async {
      final scoped = Dio(BaseOptions(baseUrl: 'http://api.test/api/'));
      final fake = FakeAdapter((options) => json(200, {'ok': true}));
      scoped.httpClientAdapter = fake;
      scoped.interceptors.add(AuthInterceptor(
        scoped,
        accessToken: () => 'new',
        language: () => 'tr',
        refresh: () async => false,
        companyId: () => company,
      ));
      await scoped.get<dynamic>('User/all');
      return fake.requests.single;
    }

    test('names the picked company', () async {
      expect((await send(7)).headers[companyHeader], '7');
    });

    test('says nothing when every company is shown', () async {
      expect((await send(null)).headers.containsKey(companyHeader), isFalse);
    });
  });
}

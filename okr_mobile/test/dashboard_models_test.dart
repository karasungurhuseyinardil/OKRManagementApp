import 'package:flutter_test/flutter_test.dart';
import 'package:okr_mobile/features/dashboard/dashboard_models.dart';

void main() {
  test('summary parses the API shape', () {
    final summary = DashboardSummary.fromJson({
      'scope': 'company',
      'periodId': 2,
      'periodName': '2026-Q4',
      'startDate': '2026-10-01T00:00:00',
      'endDate': '2026-12-31T00:00:00',
      'elapsedPercent': 72,
      'objectiveCount': 9,
      'keyResultCount': 21,
      'averageProgress': 48,
      'expectedProgress': 70,
      'health': {'onTrack': 3, 'atRisk': 2, 'offTrack': 1, 'completed': 2, 'cancelled': 1},
      'dueSoonCount': 4,
    });

    expect(summary.scope, DashboardScope.company);
    expect(summary.periodName, '2026-Q4');
    expect(summary.health.total, 9);
    expect(summary.behindCount, 3);
    expect(summary.dueSoonCount, 4);
  });

  test('trend keeps future points without an actual value', () {
    final points = DashboardData.trendFromJson({
      'points': [
        {'date': '2026-10-01T00:00:00', 'expected': 0, 'actual': 0},
        {'date': '2026-12-31T00:00:00', 'expected': 100, 'actual': null},
      ],
    });

    expect(points, hasLength(2));
    expect(points.last.actual, isNull);
    expect(points.last.expected, 100);
  });

  test('attention items, and a health value this client does not know', () {
    final attention = DashboardAttention.fromJson({
      'behind': [
        {
          'keyResultId': 4,
          'title': 'Security audit',
          'objectiveTitle': 'Raise security standards',
          'ownerName': 'Admin User',
          'progress': 30,
          'expected': 72,
          'gap': 42,
          'health': 'offTrack',
          'targetDate': '2026-12-29T22:34:17.8798602',
          'daysLeft': 25,
        },
      ],
      'dueSoon': [
        {'keyResultId': 5, 'health': 'somethingNew'},
      ],
    });

    expect(attention.behind.single.health, Health.offTrack);
    expect(attention.behind.single.gap, 42);
    expect(attention.dueSoon.single.health, Health.onTrack);
  });

  test('breakdown rows parse departments and people', () {
    final rows = BreakdownRow.listFromJson({
      'scope': 'company',
      'by': 'department',
      'rows': [
        {
          'id': 1,
          'name': 'Engineering',
          'userCount': 4,
          'objectiveCount': 6,
          'averageProgress': 55,
          'health': {'onTrack': 3, 'atRisk': 2, 'offTrack': 1},
        },
        {
          'id': null,
          'name': 'No department',
          'objectiveCount': 1,
          'averageProgress': 10,
          'health': {'offTrack': 1},
        },
      ],
    });

    expect(rows, hasLength(2));
    expect(rows.first.userCount, 4);
    expect(rows.first.behindCount, 3);
    expect(rows.last.id, isNull);
    expect(rows.last.departmentName, isNull);
  });
}

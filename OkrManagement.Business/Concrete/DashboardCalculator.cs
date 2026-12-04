using OkrManagement.Business.Options;
using OkrManagement.Common.Enum;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.ViewModel.Dashboard;

namespace OkrManagement.Business.Concrete
{
    /// <summary>
    /// The arithmetic behind the dashboards, kept free of data access and of the
    /// clock so it can be checked on its own. Every figure the web and mobile
    /// dashboards draw comes through here.
    /// </summary>
    public static class DashboardCalculator
    {
        private const int Complete = 100;

        public static bool IsCancelled(int? statusId) => statusId == (int)OkrStatus.Vazgecildi;

        /// <summary>At 100%, or marked completed by its owner short of it.</summary>
        public static bool IsCompleted(int progress, int? statusId) =>
            !IsCancelled(statusId) && (progress >= Complete || statusId == (int)OkrStatus.Tamamlandi);

        /// <summary>Share of the span from <paramref name="start"/> to <paramref name="end"/> that has passed at <paramref name="at"/>, 0-100.</summary>
        public static int ElapsedPercent(DateTime start, DateTime end, DateTime at)
        {
            if (end <= start)
            {
                return at >= end ? Complete : 0;
            }

            var share = (at - start).TotalSeconds / (end - start).TotalSeconds;

            return (int)Math.Round(Math.Clamp(share, 0, 1) * Complete);
        }

        /// <summary>
        /// Where a key result should stand if it moves in step with the calendar:
        /// from nothing at the start of the period to done on its target date. A
        /// target date outside the period falls back to the period's end: the
        /// period is what gets reviewed, so nothing is expected later than that.
        /// </summary>
        public static int ExpectedFor(DashboardKeyResult keyResult, DashboardPeriod period, DateTime at) =>
            ElapsedPercent(period.StartDate, TargetOf(keyResult, period), at);

        public static DateTime TargetOf(DashboardKeyResult keyResult, DashboardPeriod period) =>
            keyResult.TargetDate <= period.StartDate || keyResult.TargetDate > period.EndDate
                ? period.EndDate
                : keyResult.TargetDate;

        /// <summary>
        /// An objective's expected figure: its key results' expected figures,
        /// weighted the way its progress is. An objective tracked by hand is
        /// expected to keep pace with the period.
        /// </summary>
        public static int ExpectedFor(DashboardObjective objective, DashboardPeriod period, DateTime at)
        {
            if (objective.KeyResults.Count == 0)
            {
                return ElapsedPercent(period.StartDate, period.EndDate, at);
            }

            return WeightedAverage(objective.KeyResults, kr => ExpectedFor(kr, period, at));
        }

        /// <summary>
        /// How far behind the calendar a piece of work is, as a status. Completed
        /// and cancelled are decided before the gap is looked at.
        /// </summary>
        public static string HealthOf(int progress, int expected, int? statusId, DashboardOptions options)
        {
            if (IsCancelled(statusId))
            {
                return DashboardHealth.Cancelled;
            }

            if (IsCompleted(progress, statusId))
            {
                return DashboardHealth.Completed;
            }

            var gap = expected - progress;

            if (gap <= options.AtRiskGap)
            {
                return DashboardHealth.OnTrack;
            }

            return gap <= options.OffTrackGap ? DashboardHealth.AtRisk : DashboardHealth.OffTrack;
        }

        public static string HealthOf(DashboardObjective objective, DashboardPeriod period, DateTime now, DashboardOptions options) =>
            HealthOf(objective.Progress, ExpectedFor(objective, period, now), objective.StatusId, options);

        /// <summary>
        /// Where a key result stood at <paramref name="at"/>, read from its
        /// recorded updates. Today it is the stored figure, whatever wrote it.
        /// Without a recorded update nothing says when it moved, so it is taken
        /// to have stood at zero until its last change - nothing is invented in
        /// between.
        /// </summary>
        public static int KeyResultProgressAt(DashboardKeyResult keyResult, DateTime at, DateTime now)
        {
            if (at >= now)
            {
                return keyResult.Progress;
            }

            if (keyResult.Transactions.Count == 0)
            {
                return at >= keyResult.UpdatedDate ? keyResult.Progress : 0;
            }

            var last = keyResult.Transactions.LastOrDefault(t => t.Date <= at);

            return last?.EndingRate ?? keyResult.Transactions[0].StartingRate;
        }

        /// <summary>
        /// An objective's figure at a past date, rolled up from its key results
        /// with the same weights the live rollup uses.
        /// </summary>
        public static int ObjectiveProgressAt(DashboardObjective objective, DateTime at, DateTime now)
        {
            if (at >= now)
            {
                return objective.Progress;
            }

            if (objective.KeyResults.Count == 0)
            {
                return at >= objective.UpdatedDate ? objective.Progress : 0;
            }

            return WeightedAverage(objective.KeyResults, kr => KeyResultProgressAt(kr, at, now));
        }

        /// <summary>
        /// The average a scope reports: every objective that still counts, each
        /// once. Cancelled objectives are left out, as in the period report.
        /// </summary>
        public static int AverageOf(IEnumerable<DashboardObjective> objectives, Func<DashboardObjective, int> figure)
        {
            var counted = objectives.Where(o => !IsCancelled(o.StatusId)).ToList();

            return counted.Count > 0
                ? (int)Math.Round(counted.Average(o => (double)figure(o)))
                : 0;
        }

        /// <summary>
        /// The burn-up for a set of objectives: one point a week from the start of
        /// the period, plus today. Expected runs to the end of the period; actual
        /// stops at today.
        /// </summary>
        public static List<TrendPointViewModel> Trend(
            IReadOnlyCollection<DashboardObjective> objectives, DashboardPeriod period, DateTime now)
        {
            var points = new List<TrendPointViewModel>();
            var counted = objectives.Where(o => !IsCancelled(o.StatusId)).ToList();

            // A week a point keeps a quarter readable; a longer period is thinned
            // so a year still draws as a line and not a wall of dots.
            var totalDays = Math.Max(1, (period.EndDate - period.StartDate).TotalDays);
            var stepDays = Math.Max(7, (int)Math.Ceiling(totalDays / 52));

            var dates = new List<DateTime>();
            for (var date = period.StartDate; date < period.EndDate; date = date.AddDays(stepDays))
            {
                dates.Add(date);
            }

            dates.Add(period.EndDate);

            if (now > period.StartDate && now < period.EndDate && !dates.Contains(now))
            {
                dates.Add(now);
            }

            foreach (var date in dates.Order())
            {
                var expected = counted.Count > 0
                    ? (int)Math.Round(counted.Average(o => (double)ExpectedFor(o, period, date)))
                    : ElapsedPercent(period.StartDate, period.EndDate, date);

                int? actual = date <= now
                    ? AverageOf(counted, o => ObjectiveProgressAt(o, date, now))
                    : null;

                points.Add(new TrendPointViewModel { Date = date, Expected = expected, Actual = actual });
            }

            return points;
        }

        public static HealthCountsViewModel CountHealth(IEnumerable<string> healths)
        {
            var counts = new HealthCountsViewModel();

            foreach (var health in healths)
            {
                switch (health)
                {
                    case DashboardHealth.OnTrack: counts.OnTrack++; break;
                    case DashboardHealth.AtRisk: counts.AtRisk++; break;
                    case DashboardHealth.OffTrack: counts.OffTrack++; break;
                    case DashboardHealth.Completed: counts.Completed++; break;
                    case DashboardHealth.Cancelled: counts.Cancelled++; break;
                }
            }

            return counts;
        }

        /// <summary>
        /// Shares of a whole, 0-100, by weight. Items that do not count get zero;
        /// when no weight is set anywhere, everything that counts shares equally.
        /// </summary>
        public static List<int> SharesOf<T>(IReadOnlyList<T> items, Func<T, int> weight, Func<T, bool> counts)
        {
            var counting = items.Where(counts).ToList();
            var totalWeight = counting.Sum(weight);

            return items
                .Select(item =>
                {
                    if (!counts(item) || counting.Count == 0)
                    {
                        return 0;
                    }

                    return totalWeight > 0
                        ? (int)Math.Round(100.0 * weight(item) / totalWeight)
                        : (int)Math.Round(100.0 / counting.Count);
                })
                .ToList();
        }

        /// <summary>The objective rollup: by key result weight, a weight under 1 counting as 1.</summary>
        private static int WeightedAverage(IReadOnlyList<DashboardKeyResult> keyResults, Func<DashboardKeyResult, int> figure)
        {
            var totalWeight = keyResults.Sum(kr => Math.Max(kr.Weight, 1));

            return (int)Math.Round(
                keyResults.Sum(kr => (double)figure(kr) * Math.Max(kr.Weight, 1)) / totalWeight);
        }
    }
}

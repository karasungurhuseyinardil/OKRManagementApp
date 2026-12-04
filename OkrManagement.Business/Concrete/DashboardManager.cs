using System.Net;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OkrManagement.Business.Abstract;
using OkrManagement.Business.Constants;
using OkrManagement.Business.Extensions;
using OkrManagement.Business.Options;
using OkrManagement.Common.Security;
using OkrManagement.Core.Abstractions;
using OkrManagement.Core.Localization;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.ViewModel.Dashboard;

using static OkrManagement.Business.Concrete.DashboardCalculator;

namespace OkrManagement.Business.Concrete
{
    public class DashboardManager : IDashboardService
    {
        private const string ByDepartment = "department";
        private const string ByUser = "user";

        private readonly IDashboardDal _dashboardDal;
        private readonly ICurrentUserService _currentUser;
        private readonly IMessageLocalizer _localizer;
        private readonly DashboardOptions _options;
        private readonly ILogger<DashboardManager> _logger;

        public DashboardManager(
            IDashboardDal dashboardDal,
            ICurrentUserService currentUser,
            IMessageLocalizer localizer,
            IOptions<DashboardOptions> options,
            ILogger<DashboardManager> logger)
        {
            _dashboardDal = dashboardDal;
            _currentUser = currentUser;
            _localizer = localizer;
            _options = options.Value;
            _logger = logger;
        }

        public Task<IDataResult<DashboardSummaryViewModel>> GetSummaryAsync(DashboardQuery query) =>
            RunAsync(query, nameof(GetSummaryAsync), scope =>
            {
                var now = DateTime.UtcNow;
                var objectives = scope.Objectives;
                var healths = objectives.Select(o => HealthOf(o, scope.Period, now, _options)).ToList();

                return new DashboardSummaryViewModel
                {
                    Scope = scope.Name,
                    PeriodId = scope.Period.Id,
                    PeriodName = scope.Period.Name,
                    StartDate = scope.Period.StartDate,
                    EndDate = scope.Period.EndDate,
                    ElapsedPercent = ElapsedPercent(scope.Period.StartDate, scope.Period.EndDate, now),
                    ObjectiveCount = objectives.Count,
                    KeyResultCount = objectives.Sum(o => o.KeyResults.Count),
                    AverageProgress = AverageOf(objectives, o => o.Progress),
                    ExpectedProgress = objectives.Any(o => !IsCancelled(o.StatusId))
                        ? AverageOf(objectives, o => ExpectedFor(o, scope.Period, now))
                        : ElapsedPercent(scope.Period.StartDate, scope.Period.EndDate, now),
                    Health = CountHealth(healths),
                    DueSoonCount = DueSoon(scope, now).Count
                };
            });

        public Task<IDataResult<DashboardTrendViewModel>> GetTrendAsync(DashboardQuery query) =>
            RunAsync(query, nameof(GetTrendAsync), scope => new DashboardTrendViewModel
            {
                Scope = scope.Name,
                PeriodId = scope.Period.Id,
                Points = Trend(scope.Objectives, scope.Period, DateTime.UtcNow)
            });

        public async Task<IDataResult<DashboardBreakdownViewModel>> GetBreakdownAsync(DashboardQuery query, string by)
        {
            by = (by ?? string.Empty).Trim().ToLowerInvariant();
            if (by != ByDepartment && by != ByUser)
            {
                return new ErrorDataResult<DashboardBreakdownViewModel>(
                    Messages.DashboardBreakdownInvalid, (int)HttpStatusCode.BadRequest);
            }

            return await RunAsync(query, nameof(GetBreakdownAsync), scope => new DashboardBreakdownViewModel
            {
                Scope = scope.Name,
                By = by,
                PeriodId = scope.Period.Id,
                Rows = by == ByDepartment
                    ? DepartmentRows(scope, DateTime.UtcNow)
                    : PersonRows(scope, DateTime.UtcNow)
            });
        }

        public Task<IDataResult<DashboardAttentionViewModel>> GetAttentionAsync(DashboardQuery query) =>
            RunAsync(query, nameof(GetAttentionAsync), scope =>
            {
                var now = DateTime.UtcNow;

                var behind = OpenKeyResults(scope, now)
                    .Where(item => item.Health is DashboardHealth.AtRisk or DashboardHealth.OffTrack)
                    .OrderByDescending(item => item.Gap)
                    .ThenBy(item => item.TargetDate)
                    .Take(_options.AttentionListSize)
                    .ToList();

                return new DashboardAttentionViewModel
                {
                    Scope = scope.Name,
                    PeriodId = scope.Period.Id,
                    Behind = behind,
                    DueSoon = DueSoon(scope, now).Take(_options.AttentionListSize).ToList()
                };
            });

        public async Task<IDataResult<DashboardAlignmentViewModel>> GetAlignmentAsync(int? periodId)
        {
            try
            {
                var period = await _dashboardDal.GetPeriodAsync(periodId);
                if (period is null)
                {
                    return PeriodMissing<DashboardAlignmentViewModel>(periodId);
                }

                var now = DateTime.UtcNow;
                var people = (await _dashboardDal.GetPeopleAsync()).ToDictionary(p => p.Id);
                var objectives = (await _dashboardDal.GetObjectivesAsync(period.Id)).ToDictionary(o => o.Id);
                var companyObjectives = await _dashboardDal.GetCompanyObjectivesAsync(period.Id);

                var companyShares = SharesOf(companyObjectives, co => co.Weight, co => !IsCancelled(co.StatusId));
                var nodes = new List<AlignmentNodeViewModel>();

                for (var i = 0; i < companyObjectives.Count; i++)
                {
                    var companyObjective = companyObjectives[i];
                    var linked = companyObjective.LinkedObjectiveIds
                        .Where(objectives.ContainsKey)
                        .Select(id => objectives[id])
                        .ToList();

                    var linkedShares = SharesOf(linked, o => o.Weight, o => !IsCancelled(o.StatusId));
                    var children = new List<AlignmentNodeViewModel>();
                    var hidden = 0;

                    for (var j = 0; j < linked.Count; j++)
                    {
                        if (!CanOpen(linked[j], people))
                        {
                            hidden++;
                            continue;
                        }

                        children.Add(ObjectiveNode(linked[j], linkedShares[j], period, now, people));
                    }

                    nodes.Add(new AlignmentNodeViewModel
                    {
                        Id = companyObjective.Id,
                        Title = companyObjective.Title,
                        Weight = companyObjective.Weight,
                        Progress = companyObjective.Progress,
                        Health = HealthOf(companyObjective.Progress,
                            ElapsedPercent(period.StartDate, period.EndDate, now),
                            companyObjective.StatusId, _options),
                        ContributionPercent = companyShares[i],
                        Children = children,
                        HiddenChildCount = hidden
                    });
                }

                return new SuccessDataResult<DashboardAlignmentViewModel>(
                    new DashboardAlignmentViewModel { PeriodId = period.Id, CompanyObjectives = nodes },
                    Messages.DashboardGenerated);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "DashboardManager.GetAlignmentAsync failed for period {PeriodId}.", periodId);
                return new ErrorDataResult<DashboardAlignmentViewModel>(Messages.DashboardFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        // ---- Scope -------------------------------------------------------------

        /// <summary>The objectives one dashboard request may read, and the people behind them.</summary>
        private sealed class Scope
        {
            public required string Name { get; init; }
            public required DashboardPeriod Period { get; init; }
            public required List<DashboardObjective> Objectives { get; init; }

            /// <summary>The people the scope covers, for the per-person breakdown.</summary>
            public required List<DashboardPerson> People { get; init; }

            public required IReadOnlyDictionary<int, DashboardPerson> PeopleById { get; init; }
            public required List<DashboardDepartment> Departments { get; init; }
        }

        private async Task<IDataResult<T>> RunAsync<T>(DashboardQuery query, string operation, Func<Scope, T> build)
        {
            try
            {
                var resolved = await ResolveAsync(query);
                if (resolved is IErrorResult error)
                {
                    return new ErrorDataResult<T>(error.Message, error.StatusCode, error.MessageArgs?.ToArray());
                }

                return new SuccessDataResult<T>(build(resolved.Data), Messages.DashboardGenerated);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "DashboardManager.{Operation} failed for scope {Scope}.", operation, query.Scope);
                return new ErrorDataResult<T>(Messages.DashboardFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        /// <summary>
        /// Works out whose objectives the request covers and refuses a scope the
        /// caller may not read. One person: themselves, or someone below them.
        /// A team: theirs, or one below them. A department: the one they manage.
        /// The Reports permission opens every scope, the company included.
        /// </summary>
        private async Task<IDataResult<Scope>> ResolveAsync(DashboardQuery query)
        {
            var scopeName = (query.Scope ?? string.Empty).Trim().ToLowerInvariant();
            if (!DashboardScope.All.Contains(scopeName))
            {
                return new ErrorDataResult<Scope>(Messages.DashboardScopeInvalid, (int)HttpStatusCode.BadRequest);
            }

            var period = await _dashboardDal.GetPeriodAsync(query.PeriodId);
            if (period is null)
            {
                return PeriodMissing<Scope>(query.PeriodId);
            }

            var people = await _dashboardDal.GetPeopleAsync();
            var peopleById = people.ToDictionary(p => p.Id);
            var departments = await _dashboardDal.GetDepartmentsAsync();
            var callerId = _currentUser.UserId;
            var canReport = CanReadReports();

            List<DashboardPerson>? covered;

            switch (scopeName)
            {
                case DashboardScope.Me:
                case DashboardScope.Team:
                {
                    var rootId = query.UserId ?? callerId;
                    if (!peopleById.TryGetValue(rootId, out var root))
                    {
                        return new ErrorDataResult<Scope>(Messages.UserNotFound, (int)HttpStatusCode.NotFound);
                    }

                    if (rootId != callerId && !canReport && !IsBelow(rootId, callerId, peopleById))
                    {
                        return Forbidden<Scope>();
                    }

                    covered = scopeName == DashboardScope.Me
                        ? [root]
                        : people.Where(p => p.Id == rootId || IsBelow(p.Id, rootId, peopleById)).ToList();
                    break;
                }

                case DashboardScope.Department:
                {
                    var departmentId = query.DepartmentId ??
                        (peopleById.TryGetValue(callerId, out var caller) ? caller.DepartmentId : null);
                    if (departmentId is null)
                    {
                        return new ErrorDataResult<Scope>(Messages.DashboardDepartmentRequired, (int)HttpStatusCode.BadRequest);
                    }

                    var department = departments.FirstOrDefault(d => d.Id == departmentId);
                    if (department is null)
                    {
                        return new ErrorDataResult<Scope>(Messages.DepartmentNotFound, (int)HttpStatusCode.NotFound);
                    }

                    if (!canReport && department.ManagerId != callerId)
                    {
                        return Forbidden<Scope>();
                    }

                    covered = people.Where(p => p.DepartmentId == departmentId).ToList();
                    break;
                }

                default:
                {
                    if (!canReport)
                    {
                        return Forbidden<Scope>();
                    }

                    covered = null;
                    break;
                }
            }

            var objectives = await _dashboardDal.GetObjectivesAsync(period.Id);

            if (covered is not null)
            {
                var ids = covered.Select(p => p.Id).ToHashSet();
                objectives = objectives.Where(o => o.OwnerIds.Any(ids.Contains)).ToList();
            }

            return new SuccessDataResult<Scope>(new Scope
            {
                Name = scopeName,
                Period = period,
                Objectives = objectives,
                People = covered ?? people,
                PeopleById = peopleById,
                Departments = departments
            });
        }

        private bool CanReadReports() =>
            _currentUser.IsInRole(AppRoles.Admin) ||
            _currentUser.HasPermission(AppPermissions.For(AppPermissions.Reports, AppPermissions.View));

        /// <summary>
        /// Whether <paramref name="userId"/> sits anywhere below
        /// <paramref name="managerId"/>. The visited set stops a manager loop
        /// someone typed into the data.
        /// </summary>
        private static bool IsBelow(int userId, int managerId, IReadOnlyDictionary<int, DashboardPerson> people)
        {
            var visited = new HashSet<int> { userId };
            var next = people.TryGetValue(userId, out var person) ? person.ManagerId : null;

            while (next is int id && visited.Add(id))
            {
                if (id == managerId)
                {
                    return true;
                }

                next = people.TryGetValue(id, out var above) ? above.ManagerId : null;
            }

            return false;
        }

        /// <summary>
        /// An objective in the alignment tree is described to someone who could
        /// open it anyway: its owner, someone above an owner, or anyone who reads
        /// reports or other people's OKRs.
        /// </summary>
        private bool CanOpen(DashboardObjective objective, IReadOnlyDictionary<int, DashboardPerson> people)
        {
            if (CanReadReports() || _currentUser.CanViewOthersOkrs())
            {
                return true;
            }

            var callerId = _currentUser.UserId;

            return objective.OwnerIds.Any(owner => owner == callerId || IsBelow(owner, callerId, people));
        }

        // ---- Breakdown ---------------------------------------------------------

        private List<BreakdownRowViewModel> DepartmentRows(Scope scope, DateTime now)
        {
            var unassigned = _localizer.Render(Messages.DashboardUnassignedDepartment);

            // An objective belongs to its first owner's department, as in the
            // period report, so the rows add up to every objective once.
            return scope.Objectives
                .GroupBy(o => DepartmentOf(o, scope.PeopleById))
                .Select(g =>
                {
                    var department = g.Key is int id ? scope.Departments.FirstOrDefault(d => d.Id == id) : null;
                    var objectives = g.ToList();

                    return new BreakdownRowViewModel
                    {
                        Id = g.Key,
                        Name = department?.Name ?? unassigned,
                        UserCount = scope.People.Count(p => p.DepartmentId == g.Key),
                        ObjectiveCount = objectives.Count,
                        AverageProgress = AverageOf(objectives, o => o.Progress),
                        Health = CountHealth(objectives.Select(o => HealthOf(o, scope.Period, now, _options)))
                    };
                })
                .OrderBy(row => row.Name)
                .ToList();
        }

        private List<BreakdownRowViewModel> PersonRows(Scope scope, DateTime now)
        {
            return scope.People
                .Select(person =>
                {
                    var objectives = scope.Objectives.Where(o => o.OwnerIds.Contains(person.Id)).ToList();

                    return new BreakdownRowViewModel
                    {
                        Id = person.Id,
                        Name = person.Name,
                        DepartmentId = person.DepartmentId,
                        DepartmentName = person.DepartmentName,
                        ObjectiveCount = objectives.Count,
                        AverageProgress = AverageOf(objectives, o => o.Progress),
                        Health = CountHealth(objectives.Select(o => HealthOf(o, scope.Period, now, _options))),
                        Objectives = objectives
                            .OrderByDescending(o => o.Weight)
                            .ThenBy(o => o.Title)
                            .Select(o => new ObjectiveCellViewModel
                            {
                                Id = o.Id,
                                Title = o.Title,
                                Progress = o.Progress,
                                Health = HealthOf(o, scope.Period, now, _options)
                            })
                            .ToList()
                    };
                })
                .OrderBy(row => row.DepartmentName)
                .ThenBy(row => row.Name)
                .ToList();
        }

        private static int? DepartmentOf(DashboardObjective objective, IReadOnlyDictionary<int, DashboardPerson> people) =>
            objective.OwnerIds
                .Select(id => people.TryGetValue(id, out var person) ? person.DepartmentId : null)
                .FirstOrDefault(id => id is not null);

        // ---- Attention ---------------------------------------------------------

        /// <summary>
        /// Key results still being worked on: not done, under an objective that
        /// is neither completed nor cancelled.
        /// </summary>
        private IEnumerable<AttentionItemViewModel> OpenKeyResults(Scope scope, DateTime now)
        {
            foreach (var objective in scope.Objectives)
            {
                if (IsCancelled(objective.StatusId) || IsCompleted(objective.Progress, objective.StatusId))
                {
                    continue;
                }

                foreach (var keyResult in objective.KeyResults.Where(kr => kr.Progress < 100))
                {
                    var expected = ExpectedFor(keyResult, scope.Period, now);
                    var target = TargetOf(keyResult, scope.Period);

                    yield return new AttentionItemViewModel
                    {
                        KeyResultId = keyResult.Id,
                        Title = keyResult.Title,
                        ObjectiveId = objective.Id,
                        ObjectiveTitle = objective.Title,
                        OwnerId = keyResult.OwnerId,
                        OwnerName = keyResult.OwnerName,
                        Progress = keyResult.Progress,
                        Expected = expected,
                        Gap = expected - keyResult.Progress,
                        Health = HealthOf(keyResult.Progress, expected, null, _options),
                        TargetDate = target,
                        DaysLeft = (target.Date - now.Date).Days
                    };
                }
            }
        }

        /// <summary>
        /// Open key results due within the window, overdue ones included. A closed
        /// period has been reviewed; nothing in it is due any more.
        /// </summary>
        private List<AttentionItemViewModel> DueSoon(Scope scope, DateTime now)
        {
            if (scope.Period.IsClosed)
            {
                return [];
            }

            return OpenKeyResults(scope, now)
                .Where(item => item.DaysLeft <= _options.DueSoonDays)
                .OrderBy(item => item.TargetDate)
                .ToList();
        }

        // ---- Alignment ---------------------------------------------------------

        private AlignmentNodeViewModel ObjectiveNode(
            DashboardObjective objective, int share, DashboardPeriod period, DateTime now,
            IReadOnlyDictionary<int, DashboardPerson> people)
        {
            var keyResults = objective.KeyResults.ToList();
            var keyResultShares = SharesOf(keyResults, kr => Math.Max(kr.Weight, 1), _ => true);

            return new AlignmentNodeViewModel
            {
                Id = objective.Id,
                Title = objective.Title,
                Weight = objective.Weight,
                Progress = objective.Progress,
                Health = HealthOf(objective, period, now, _options),
                ContributionPercent = share,
                Owners = objective.OwnerIds
                    .Where(people.ContainsKey)
                    .Select(id => people[id].Name)
                    .ToList(),
                Children = keyResults
                    .Select((kr, k) => new AlignmentNodeViewModel
                    {
                        Id = kr.Id,
                        Title = kr.Title,
                        Weight = kr.Weight,
                        Progress = kr.Progress,
                        Health = HealthOf(kr.Progress, ExpectedFor(kr, period, now), null, _options),
                        ContributionPercent = keyResultShares[k],
                        Owners = [kr.OwnerName]
                    })
                    .ToList()
            };
        }

        // ---- Results -----------------------------------------------------------

        private static IDataResult<T> Forbidden<T>() =>
            new ErrorDataResult<T>(Messages.NotAuthorized, (int)HttpStatusCode.Forbidden);

        private static IDataResult<T> PeriodMissing<T>(int? periodId) =>
            new ErrorDataResult<T>(
                periodId is null ? Messages.PeriodCurrentNotFound : Messages.PeriodNotFound,
                (int)HttpStatusCode.NotFound);
    }
}

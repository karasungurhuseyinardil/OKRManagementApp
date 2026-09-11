using Microsoft.EntityFrameworkCore;
using OkrManagement.Common.Enum;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.DataAccess.Concrete.Context;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.Report;

namespace OkrManagement.DataAccess.Concrete.EntityFramework
{
    public class EfReportDal : IReportDal
    {
        private const int AtRiskBelow = 40;
        private const int CompleteAt = 100;

        private const string UnassignedDepartment = "Departmansız";

        private readonly OkrManagementContext _context;

        public EfReportDal(OkrManagementContext context)
        {
            _context = context;
        }

        public async Task<PeriodReportViewModel?> GetPeriodReportAsync(int periodId)
        {
            var period = await _context.Periods.AsNoTracking().FirstOrDefaultAsync(p => p.Id == periodId);
            if (period is null)
            {
                return null;
            }

            // Flattened first, grouped after: an objective is tied to a department
            // through its owner, which is a link table away and not worth pushing
            // into a single grouped query.
            var objectives = await _context.OkrObjectives
                .AsNoTracking()
                .Where(o => o.IsActive && o.PeriodId == periodId)
                .Select(o => new ObjectiveRow
                {
                    Progress = o.Progress ?? 0,
                    StatusId = o.StatusId,
                    Department = o.OkrObjectiveUsers
                        .Where(ou => ou.IsActive && ou.User != null)
                        .Select(ou => ou.User!.Departments)
                        .FirstOrDefault(),
                    KeyResultCount = o.KeyResults.Count(kr => kr.IsActive)
                })
                .ToListAsync();

            var companyObjectives = await _context.CompanyObjectives
                .AsNoTracking()
                .Where(co => co.IsActive && co.PeriodId == periodId)
                .Select(co => co.Progress ?? 0)
                .ToListAsync();

            // Headcount comes from the department itself, not from who happens to
            // have written an objective this quarter.
            var headcountByDepartment = await _context.Users
                .AsNoTracking()
                .Where(u => u.IsActive)
                .GroupBy(u => u.DepartmentID)
                .Select(g => new { DepartmentId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.DepartmentId ?? 0, x => x.Count);

            var departments = objectives
                .GroupBy(o => new
                {
                    Id = o.Department?.Id,
                    Name = o.Department?.Name ?? UnassignedDepartment
                })
                .Select(g => new DepartmentReportRowViewModel
                {
                    DepartmentId = g.Key.Id,
                    DepartmentName = g.Key.Name,
                    UserCount = headcountByDepartment.TryGetValue(g.Key.Id ?? 0, out var headcount) ? headcount : 0,
                    ObjectiveCount = g.Count(),
                    CompletedObjectiveCount = g.Count(o => o.IsCompleted),
                    AtRiskObjectiveCount = g.Count(o => o.IsAtRisk),
                    CancelledObjectiveCount = g.Count(o => o.IsCancelled),
                    AverageProgress = AverageOf(g)
                })
                .OrderBy(d => d.DepartmentName)
                .ToList();

            return new PeriodReportViewModel
            {
                PeriodId = period.Id,
                PeriodName = period.Name,
                StartDate = period.StartDate,
                EndDate = period.EndDate,

                CompanyObjectiveCount = companyObjectives.Count,
                CompanyAverageProgress = companyObjectives.Count > 0
                    ? (int)Math.Round(companyObjectives.Average())
                    : 0,

                ObjectiveCount = objectives.Count,
                CompletedObjectiveCount = objectives.Count(o => o.IsCompleted),
                AtRiskObjectiveCount = objectives.Count(o => o.IsAtRisk),
                CancelledObjectiveCount = objectives.Count(o => o.IsCancelled),
                AverageProgress = AverageOf(objectives),
                KeyResultCount = objectives.Sum(o => o.KeyResultCount),

                Departments = departments
            };
        }

        /// <summary>
        /// A cancelled objective was given up: counted, so the rows still add up
        /// to every objective in the period, but left out of the average. A
        /// department with nothing else reports 0 rather than failing.
        /// </summary>
        private static int AverageOf(IEnumerable<ObjectiveRow> objectives)
        {
            var counted = objectives.Where(o => !o.IsCancelled).ToList();

            return counted.Count > 0
                ? (int)Math.Round(counted.Average(o => (double)o.Progress))
                : 0;
        }

        private sealed class ObjectiveRow
        {
            public int Progress { get; init; }
            public int? StatusId { get; init; }
            public Department? Department { get; init; }
            public int KeyResultCount { get; init; }

            public bool IsCancelled => StatusId == (int)OkrStatus.Vazgecildi;

            /// <summary>At 100%, or marked completed by its owner short of it.</summary>
            public bool IsCompleted =>
                !IsCancelled && (Progress >= CompleteAt || StatusId == (int)OkrStatus.Tamamlandi);

            /// <summary>Still open and under 40% - the ones worth talking about in a review.</summary>
            public bool IsAtRisk => !IsCancelled && !IsCompleted && Progress < AtRiskBelow;
        }
    }
}

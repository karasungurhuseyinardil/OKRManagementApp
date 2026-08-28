using Microsoft.EntityFrameworkCore;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.DataAccess.Concrete.Context;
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
                .Select(o => new
                {
                    o.Id,
                    Progress = o.Progress ?? 0,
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
                    CompletedObjectiveCount = g.Count(o => o.Progress >= CompleteAt),
                    AtRiskObjectiveCount = g.Count(o => o.Progress < AtRiskBelow),
                    AverageProgress = (int)Math.Round(g.Average(o => (double)o.Progress))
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
                CompletedObjectiveCount = objectives.Count(o => o.Progress >= CompleteAt),
                AtRiskObjectiveCount = objectives.Count(o => o.Progress < AtRiskBelow),
                AverageProgress = objectives.Count > 0
                    ? (int)Math.Round(objectives.Average(o => (double)o.Progress))
                    : 0,
                KeyResultCount = objectives.Sum(o => o.KeyResultCount),

                Departments = departments
            };
        }
    }
}

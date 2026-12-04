using Microsoft.EntityFrameworkCore;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.DataAccess.Concrete.Context;

namespace OkrManagement.DataAccess.Concrete.EntityFramework
{
    public class EfDashboardDal : IDashboardDal
    {
        private readonly OkrManagementContext _context;

        public EfDashboardDal(OkrManagementContext context)
        {
            _context = context;
        }

        public async Task<DashboardPeriod?> GetPeriodAsync(int? periodId)
        {
            var query = _context.Periods.AsNoTracking().Where(p => p.IsActive);

            query = periodId is int id
                ? query.Where(p => p.Id == id)
                : query.Where(p => p.IsCurrent);

            return await query
                .Select(p => new DashboardPeriod(p.Id, p.Name, p.StartDate, p.EndDate, p.IsClosed))
                .FirstOrDefaultAsync();
        }

        public async Task<List<DashboardPerson>> GetPeopleAsync()
        {
            var people = await _context.Users
                .AsNoTracking()
                .Where(u => u.IsActive)
                .Select(u => new
                {
                    u.Id,
                    u.FirstName,
                    u.LastName,
                    u.ManagerID,
                    u.DepartmentID,
                    DepartmentName = u.Departments == null ? null : u.Departments.Name
                })
                .ToListAsync();

            return people
                .Select(u => new DashboardPerson(u.Id, $"{u.FirstName} {u.LastName}", u.ManagerID, u.DepartmentID, u.DepartmentName))
                .ToList();
        }

        public async Task<List<DashboardDepartment>> GetDepartmentsAsync()
        {
            var departments = await _context.Departments
                .AsNoTracking()
                .Where(d => d.IsActive)
                .Select(d => new { d.Id, d.Name, d.DepartmentManagerID })
                .ToListAsync();

            return departments
                .Select(d => new DashboardDepartment(d.Id, d.Name, d.DepartmentManagerID))
                .ToList();
        }

        public async Task<List<DashboardObjective>> GetObjectivesAsync(int periodId)
        {
            // Read flat, put together here: four plain queries are easier on
            // SQLite than one nested projection, and the period is small.
            var objectives = await _context.OkrObjectives
                .AsNoTracking()
                .Where(o => o.IsActive && o.PeriodId == periodId)
                .Select(o => new { o.Id, o.Title, o.Weight, o.Progress, o.StatusId, o.UpdatedDate })
                .ToListAsync();

            var objectiveIds = objectives.Select(o => o.Id).ToList();

            var owners = await _context.OkrObjectiveUsers
                .AsNoTracking()
                .Where(ou => ou.IsActive && ou.UserId != null && objectiveIds.Contains(ou.OkrObjectiveId))
                .Select(ou => new { ou.OkrObjectiveId, UserId = ou.UserId!.Value })
                .ToListAsync();

            var keyResults = await _context.KeyResults
                .AsNoTracking()
                .Where(kr => kr.IsActive && objectiveIds.Contains(kr.OkrObjectiveId))
                .Select(kr => new
                {
                    kr.Id,
                    kr.Title,
                    kr.OkrObjectiveId,
                    kr.OwnerId,
                    OwnerName = kr.Owner.FirstName + " " + kr.Owner.LastName,
                    kr.Weight,
                    kr.Progress,
                    kr.TargetDate,
                    kr.UpdatedDate
                })
                .ToListAsync();

            var keyResultIds = keyResults.Select(kr => kr.Id).ToList();

            var transactions = await _context.KeyResultTransactions
                .AsNoTracking()
                .Where(t => t.IsActive && keyResultIds.Contains(t.KeyResultId))
                .Select(t => new { t.KeyResultId, t.UpdatedDate, t.StartingRate, t.EndingRate })
                .ToListAsync();

            var transactionsByKeyResult = transactions
                .GroupBy(t => t.KeyResultId)
                .ToDictionary(
                    g => g.Key,
                    g => (IReadOnlyList<DashboardTransaction>)g
                        .OrderBy(t => t.UpdatedDate)
                        .Select(t => new DashboardTransaction(t.UpdatedDate, t.StartingRate, t.EndingRate))
                        .ToList());

            var keyResultsByObjective = keyResults
                .GroupBy(kr => kr.OkrObjectiveId)
                .ToDictionary(
                    g => g.Key,
                    g => (IReadOnlyList<DashboardKeyResult>)g
                        .Select(kr => new DashboardKeyResult(
                            kr.Id, kr.Title, kr.OwnerId, kr.OwnerName, kr.Weight, kr.Progress ?? 0,
                            kr.TargetDate, kr.UpdatedDate,
                            transactionsByKeyResult.TryGetValue(kr.Id, out var history) ? history : []))
                        .ToList());

            var ownersByObjective = owners
                .GroupBy(o => o.OkrObjectiveId)
                .ToDictionary(g => g.Key, g => (IReadOnlyList<int>)g.Select(o => o.UserId).Distinct().ToList());

            return objectives
                .Select(o => new DashboardObjective(
                    o.Id, o.Title, o.Weight, o.Progress ?? 0, o.StatusId, o.UpdatedDate,
                    ownersByObjective.TryGetValue(o.Id, out var ownerIds) ? ownerIds : [],
                    keyResultsByObjective.TryGetValue(o.Id, out var own) ? own : []))
                .ToList();
        }

        public async Task<List<DashboardCompanyObjective>> GetCompanyObjectivesAsync(int periodId)
        {
            var companyObjectives = await _context.CompanyObjectives
                .AsNoTracking()
                .Where(co => co.IsActive && co.PeriodId == periodId)
                .Select(co => new { co.Id, co.Title, co.Weight, co.Progress, co.StatusId })
                .ToListAsync();

            var ids = companyObjectives.Select(co => co.Id).ToList();

            var links = await _context.CompanyObjectiveOkrObjectives
                .AsNoTracking()
                .Where(l => l.IsActive && ids.Contains(l.CompanyObjectiveId) && l.Objective.IsActive)
                .Select(l => new { l.CompanyObjectiveId, l.ObjectiveId })
                .ToListAsync();

            var linksByCompanyObjective = links
                .GroupBy(l => l.CompanyObjectiveId)
                .ToDictionary(g => g.Key, g => (IReadOnlyList<int>)g.Select(l => l.ObjectiveId).Distinct().ToList());

            return companyObjectives
                .OrderByDescending(co => co.Weight)
                .ThenBy(co => co.Title)
                .Select(co => new DashboardCompanyObjective(
                    co.Id, co.Title, co.Weight, co.Progress ?? 0, co.StatusId,
                    linksByCompanyObjective.TryGetValue(co.Id, out var linked) ? linked : []))
                .ToList();
        }
    }
}

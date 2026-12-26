using Microsoft.EntityFrameworkCore;
using OkrManagement.Core.DataAccess.Concrete.EntityFramework;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.DataAccess.Concrete.Context;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.CompanyObjective;
using OkrManagement.ViewModel.KeyResult;
using OkrManagement.ViewModel.Objective;

namespace OkrManagement.DataAccess.Concrete.EntityFramework
{
    public class EfCompanyObjectiveDal : EfEntityRepositoryBase<CompanyObjective, OkrManagementContext>, ICompanyObjectiveDal
    {
        private readonly OkrManagementContext _context;

        public EfCompanyObjectiveDal(OkrManagementContext context) : base(context)
        {
            _context = context;
        }

        public async Task<CompanyObjectiveDetailViewModel?> GetCompanyObjectiveWithOkrObjectivesAsync(int companyObjectiveId)
        {
            var companyObjective = await _context.CompanyObjectives
                .Include(co => co.CompanyObjectiveOkrObjectives)
                .ThenInclude(coo => coo.Objective)
                .ThenInclude(o => o.OkrObjectiveUsers)
                .ThenInclude(ou => ou.User)
                // Key results too: the detail view renders the same OKR card as
                // every other page, and that card expands into them.
                .Include(co => co.CompanyObjectiveOkrObjectives)
                .ThenInclude(coo => coo.Objective)
                .ThenInclude(o => o.KeyResults)
                .FirstOrDefaultAsync(co => co.Id == companyObjectiveId && co.IsActive);

            if (companyObjective == null)
            {
                return null;
            }

            var okrObjectives = companyObjective.CompanyObjectiveOkrObjectives
                 .Where(coo => coo.Objective.IsActive && coo.Objective.StatusId != 3)
         .Select(coo => new OkrObjectiveViewModel
         {
             Id = coo.Objective.Id,
             Title = coo.Objective.Title,
             CreatedDate = coo.Objective.CreatedDate,
             Weight = coo.Objective.Weight,
             Progress = coo.Objective.Progress,
             StatusId = coo.Objective.StatusId,
             CreatedByUserName = coo.Objective.OkrObjectiveUsers
                .Select(ou => ou.User)
                .FirstOrDefault(u => u != null) is { } owner
                    ? $"{owner.FirstName} {owner.LastName}"
                    : "Unknown",
             KeyResults = coo.Objective.KeyResults
                .Where(kr => kr.IsActive)
                .Select(kr => new KeyResultViewModel
                {
                    Id = kr.Id,
                    Title = kr.Title,
                    TargetDate = kr.TargetDate,
                    CreatedDate = kr.CreatedDate,
                    Progress = kr.Progress,
                    Weight = kr.Weight,
                    StartValue = kr.StartValue,
                    TargetValue = kr.TargetValue,
                    CurrentValue = kr.CurrentValue,
                    Unit = kr.Unit,
                    IsProgressDerived = kr.KeyResultOkrObjectives
                        .Any(a => a.IsActive && a.Objective.IsActive && a.Objective.StatusId != 3) // 3: cancelled
                }).ToList()
         }).ToList();

            var totalWeight = okrObjectives.Sum(o => o.Weight);

            okrObjectives.ForEach(o => o.TotalWeight = totalWeight);

            return new CompanyObjectiveDetailViewModel
            {
                Id = companyObjective.Id,
                Title = companyObjective.Title,
                Weight = companyObjective.Weight,
                CreatedDate = companyObjective.CreatedDate,
                Progress = companyObjective.Progress,
                StatusId = companyObjective.StatusId,
                OkrObjectives = okrObjectives
            };
        }
    }
}
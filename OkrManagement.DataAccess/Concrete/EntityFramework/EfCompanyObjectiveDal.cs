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
                    : "Unknown"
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
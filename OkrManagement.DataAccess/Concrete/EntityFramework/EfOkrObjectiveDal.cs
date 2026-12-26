using Microsoft.EntityFrameworkCore;
using OkrManagement.Core.DataAccess.Concrete.EntityFramework;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.DataAccess.Concrete.Context;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.KeyResult;
using OkrManagement.ViewModel.Objective;
using OkrManagement.ViewModel.OkrObjectiveTransaction;

namespace OkrManagement.DataAccess.Concrete.EntityFramework
{
    public class EfOkrObjectiveDal : EfEntityRepositoryBase<OkrObjective, OkrManagementContext>, IOkrObjectiveDal
    {
        private readonly OkrManagementContext _context;

        public EfOkrObjectiveDal(OkrManagementContext context) : base(context)
        {
            _context = context;
        }

        public async Task<List<OkrObjectiveViewModel>> GetOkrObjectivesByUserIdAsync(int userId, int? periodId = null)
        {
            var objectives = await _context.OkrObjectiveUsers
                .Where(ou => ou.UserId == userId)
                .Select(ou => ou.Objective)
                .Where(o => o.IsActive)
                .Where(o => periodId == null || o.PeriodId == periodId)
                .Select(o => new OkrObjectiveViewModel
                {
                    Id = o.Id,
                    Title = o.Title,
                    CreatedDate = o.CreatedDate,
                    UpdatedDate = o.UpdatedDate,
                    Weight = o.Weight,
                    Progress = o.Progress,
                    StatusId = o.StatusId,
                    PeriodId = o.PeriodId,
                    CreatedByUserName = o.OkrObjectiveUsers
                                    .Where(ou => ou.Objective.Id == o.Id)
                                    .Select(ou => ou.User == null ? null : $"{ou.User.FirstName} {ou.User.LastName}")
                                    .FirstOrDefault(),
                    CompanyObjectiveId = o.CompanyObjectiveOkrObjectives
                                    .Where(l => l.IsActive)
                                    .Select(l => (int?)l.CompanyObjectiveId)
                                    .FirstOrDefault(),
                    CompanyObjectiveTitle = o.CompanyObjectiveOkrObjectives
                                    .Where(l => l.IsActive)
                                    .Select(l => l.CompanyObjective.Title)
                                    .FirstOrDefault(),
                    KeyResults = o.KeyResults
                                .Where(o => o.IsActive)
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
                                })
                                .ToList()
                })
                .ToListAsync();

            return objectives;
        }

        public async Task<OkrObjectiveTViewModel?> GetOkrObjectiveWithTransactionsAsync(int okrObjectiveId)
        {
            var objective = await _context.OkrObjectives
                .Where(o => o.Id == okrObjectiveId && o.IsActive)
                .Include(o => o.OkrObjectiveTransactions)
                .ThenInclude(t => t.UpdatedByUser)
                .ToListAsync();

            if (objective == null || !objective.Any())
            {
                return null;
            }

            var totalWeight = objective.Sum(o => o.Weight);

            var okrObjective = objective.First();

            var viewModel = new OkrObjectiveTViewModel
            {
                Id = okrObjective.Id,
                Title = okrObjective.Title,
                Weight = okrObjective.Weight,
                CreatedDate = okrObjective.CreatedDate,
                UpdatedDate = okrObjective.UpdatedDate,
                Progress = okrObjective.Progress,
                TotalWeight = totalWeight,
                StatusId = okrObjective.StatusId,
                OkrObjectiveTransactionViewModels = okrObjective.OkrObjectiveTransactions
                    .Select(t => new OkrObjectiveTransactionViewModel
                    {
                        Id = t.Id,
                        Content = t.Content,
                        UpdatedByUserFullName = $"{t.UpdatedByUser.FirstName} {t.UpdatedByUser.LastName}",
                        UpdatedDate = t.UpdatedDate
                    }).ToList()
            };

            return viewModel;
        }
    }
}
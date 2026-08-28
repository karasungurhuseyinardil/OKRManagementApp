using OkrManagement.Core.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.Objective;

namespace OkrManagement.DataAccess.Abstract
{
    public interface IOkrObjectiveDal : IEntityRepository<OkrObjective>
    {
        /// <summary>A user's objectives, optionally narrowed to one period.</summary>
        Task<List<OkrObjectiveViewModel>> GetOkrObjectivesByUserIdAsync(int userId, int? periodId = null);
        Task<OkrObjectiveTViewModel?> GetOkrObjectiveWithTransactionsAsync(int okrObjectiveId);
    }
}
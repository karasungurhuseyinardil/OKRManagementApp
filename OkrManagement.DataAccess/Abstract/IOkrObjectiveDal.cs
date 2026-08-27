using OkrManagement.Core.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.Objective;

namespace OkrManagement.DataAccess.Abstract
{
    public interface IOkrObjectiveDal : IEntityRepository<OkrObjective>
    {
        Task<List<OkrObjectiveViewModel>> GetOkrObjectivesByUserIdAsync(int userId);
        Task<OkrObjectiveTViewModel?> GetOkrObjectiveWithTransactionsAsync(int okrObjectiveId);
    }
}
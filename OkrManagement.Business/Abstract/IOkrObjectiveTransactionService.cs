using OkrManagement.Core.Utilities.Results;
using OkrManagement.ViewModel.Objective;
using OkrManagement.ViewModel.OkrObjectiveTransaction;

namespace OkrManagement.Business.Abstract
{
    public interface IOkrObjectiveTransactionService
    {
        Task<IResult> CreateOkrObjectiveTransaction(AddOkrObjectiveTransactionViewModel okrObjectiveTransactionViewModel);
        Task<IDataResult<OkrObjectiveTViewModel>> GetOkrObjectiveTransactionAsync(int okrObjectiveId);
    }
}

using OkrManagement.Core.Utilities.Results;
using OkrManagement.ViewModel.KeyResultTransaction;

namespace OkrManagement.Business.Abstract
{
    public interface IKeyResultTransactionService
    {
        Task<IResult> CreateKeyResultTransaction(AddKeyResultTransactionViewModel addKeyResultTransactionViewModel);

        Task<IDataResult<List<KeyResultTransactionViewModel>>> GetKeyResultTransactionsAsync(int keyResultId);
    }
}

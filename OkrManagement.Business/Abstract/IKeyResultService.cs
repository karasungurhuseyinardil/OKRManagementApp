using OkrManagement.Core.Utilities.Results;
using OkrManagement.ViewModel.KeyResult;
namespace OkrManagement.Business.Abstract
{
    public interface IKeyResultService
    {
        Task<IDataResult<int>> CreateKeyResultAsync(AddKeyResultViewModel keyResultViewModel);
        Task<IResult> DeleteKeyResultAsync(int id);
        Task<IResult> UpdateKeyResultAsync(UpdateKeyResultViewModel keyResultViewModel, int id);


    }
}

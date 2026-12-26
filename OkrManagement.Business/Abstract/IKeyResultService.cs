using OkrManagement.Core.Utilities.Results;
using OkrManagement.ViewModel.KeyResult;
namespace OkrManagement.Business.Abstract
{
    public interface IKeyResultService
    {
        Task<IDataResult<int>> CreateKeyResultAsync(AddKeyResultViewModel keyResultViewModel);
        Task<IResult> DeleteKeyResultAsync(int id);
        Task<IResult> UpdateKeyResultAsync(UpdateKeyResultViewModel keyResultViewModel, int id);

        /// <summary>
        /// Moves the progress and writes the history entry as one step: either both
        /// are kept or neither, and the starting figure is the stored one.
        /// </summary>
        Task<IResult> CheckInAsync(int id, KeyResultCheckInViewModel checkIn);
    }
}

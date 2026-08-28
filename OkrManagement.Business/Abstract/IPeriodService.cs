using OkrManagement.Core.Utilities.Results;
using OkrManagement.ViewModel.Period;

namespace OkrManagement.Business.Abstract
{
    public interface IPeriodService
    {
        Task<IDataResult<List<PeriodViewModel>>> GetAllPeriodsAsync();

        Task<IDataResult<PeriodViewModel>> GetCurrentPeriodAsync();

        Task<IResult> CreatePeriodAsync(AddPeriodViewModel periodViewModel);

        Task<IResult> UpdatePeriodAsync(int id, UpdatePeriodViewModel periodViewModel);

        Task<IResult> SetCurrentPeriodAsync(int id);

        Task<IResult> DeletePeriodAsync(int id);

        /// <summary>
        /// Id of the current period, or null when none is marked. Other managers
        /// use it to stamp objectives as they are created.
        /// </summary>
        Task<int?> GetCurrentPeriodIdAsync();
    }
}

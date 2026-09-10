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

        /// <summary>Marks a cycle finished, so nothing writes to its objectives any more.</summary>
        Task<IResult> ClosePeriodAsync(int id);

        /// <summary>Opens a closed cycle back up, for when it was closed too early.</summary>
        Task<IResult> ReopenPeriodAsync(int id);

        /// <summary>
        /// True when the period exists and is closed. Other managers call this
        /// before writing anything that belongs to a cycle.
        /// </summary>
        Task<bool> IsPeriodClosedAsync(int? periodId);

        /// <summary>
        /// Id of the current period, or null when none is marked. Other managers
        /// use it to stamp objectives as they are created.
        /// </summary>
        Task<int?> GetCurrentPeriodIdAsync();
    }
}

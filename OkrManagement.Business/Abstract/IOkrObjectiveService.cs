using OkrManagement.Core.Utilities.Results;
using OkrManagement.ViewModel.Objective;

namespace OkrManagement.Business.Abstract
{
    public interface IOkrObjectiveService
    {
        Task<IResult> CreateDepartmanObjectiveAsync(AddDepartmentOkrObjectiveViewModel objectiveViewModel);

        Task<IResult> CreateObjectiveAsync(AddOkrObjectiveViewModel objectiveViewModel);

        Task<IResult> UpdateOkrObjectiveAsync(UpdateOkrObjectiveViewModel objectiveViewModel, int id);

        Task<IResult> UpdateDepartmentOkrObjectiveAsync(UpdateDepartmentOkrObjectiveViewModel objectiveViewModel, int id);

        Task<IResult> DeleteObjectiveAsync(int id);

        /// <summary>
        /// Copies the caller's unfinished objectives, with their key results, from
        /// one cycle into another. Progress starts over; an objective already
        /// finished, or already carried, is left where it is.
        /// </summary>
        Task<IDataResult<CarryOverResultViewModel>> CarryOverObjectivesAsync(CarryOverObjectivesViewModel model);

        /// <summary>A user's objectives, optionally narrowed to one period.</summary>
        Task<IDataResult<List<OkrObjectiveViewModel>>> GetOkrObjectivesByUserIdAsync(int userId, int? periodId = null);
    }
}
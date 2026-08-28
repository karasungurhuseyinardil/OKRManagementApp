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

        /// <summary>A user's objectives, optionally narrowed to one period.</summary>
        Task<IDataResult<List<OkrObjectiveViewModel>>> GetOkrObjectivesByUserIdAsync(int userId, int? periodId = null);
    }
}
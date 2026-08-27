using OkrManagement.Core.Utilities.Results;
using OkrManagement.ViewModel.Status;

namespace OkrManagement.Business.Abstract
{
    public interface IStatusService
    {
        Task<IDataResult<List<StatusViewModel>>> GetAllStatusesAsync();
    }
}
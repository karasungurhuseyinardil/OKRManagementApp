using OkrManagement.Core.Utilities.Results;
using OkrManagement.ViewModel.Department;

namespace OkrManagement.Business.Abstract
{
    public interface IDepartmentService
    {
        Task<IDataResult<List<DepartmentViewModel>>> GetAllDepartmentsAsync();

        Task<IResult> CreateDepartmentAsync(DepartmentViewModel departmentViewModel);

        Task<IResult> UpdateDepartmentAsync(int id, DepartmentViewModel departmentViewModel);

        Task<IResult> DeleteDepartmentAsync(int id);

        /// <summary>Names who runs the department, or with null, that nobody does.</summary>
        Task<IResult> SetDepartmentManagerAsync(int id, int? userId);

        Task<int?> GetDepartmentIdByNameAsync(string departmentName);

        Task<bool> IsUserDepartmentManagerAsync(int id);

    }
}
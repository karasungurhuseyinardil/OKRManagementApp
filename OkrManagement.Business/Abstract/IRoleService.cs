using OkrManagement.Core.Utilities.Results;
using OkrManagement.ViewModel.Role;

namespace OkrManagement.Business.Abstract
{
    public interface IRoleService
    {
        Task<IDataResult<List<RoleViewModel>>> GetAllRolesAsync();
        
        Task<IResult> CreateRoleAsync(RoleViewModel roleViewModel);
        
        Task<IResult> UpdateRoleAsync(int id, RoleViewModel roleViewModel);
        
        Task<IResult> DeleteRoleAsync(int id);
    }
}

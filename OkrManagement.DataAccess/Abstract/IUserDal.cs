using OkrManagement.Core.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.User;

namespace OkrManagement.DataAccess.Abstract
{
    public interface IUserDal : IEntityRepository<User>
    {
        Task<UserDetailViewModel?> GetUserDetailsByIdAsync(int userId);

        Task<string> GetUserRoleNameAsync(int userId);

        Task<List<UserViewModel>> GetAllUsersWithDetailsAsync();

        Task<List<ManagerViewModel>> GetSubordinatesAsync(int managerId);
    }
}
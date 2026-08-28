using OkrManagement.Core.DataAccess.Abstract;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.User;

namespace OkrManagement.DataAccess.Abstract
{
    public interface IUserDal : IEntityRepository<User>
    {
        Task<UserDetailViewModel?> GetUserDetailsByIdAsync(int userId);

        Task<string> GetUserRoleNameAsync(int userId);

        /// <summary>
        /// One page of users, optionally narrowed by a search over name, e-mail
        /// and department. Ordered by name so paging is stable.
        /// </summary>
        Task<PagedResult<UserViewModel>> GetUsersPageAsync(string? search, int page, int pageSize);

        /// <summary>Headline counts, computed in the database.</summary>
        Task<UserStatsViewModel> GetStatsAsync();

        Task<List<ManagerViewModel>> GetSubordinatesAsync(int managerId);
    }
}
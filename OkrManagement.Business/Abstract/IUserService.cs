using OkrManagement.Core.Utilities.Results;
using OkrManagement.ViewModel.User;

namespace OkrManagement.Business.Abstract
{
    public interface IUserService
    {
        /// <summary>
        /// One page of users, optionally filtered by a search term. Paged rather
        /// than unbounded: this list grows with the organization.
        /// </summary>
        Task<IDataResult<PagedResult<UserViewModel>>> GetUsersPageAsync(string? search, int? page, int? pageSize);

        /// <summary>Headline user counts for the dashboard.</summary>
        Task<IDataResult<UserStatsViewModel>> GetStatsAsync();

        Task<IDataResult<UserDetailViewModel>> GetUserDetailByIdAsync(int id);

        Task<IResult> DeactivateUserAsync(int id, UpdateUserViewModel userActiveViewModel);

        Task<IResult> CreateUserAsync(CreateUserViewModel userViewModel);

        Task<IResult> UpdateUserAsync(int id, UpdateUserViewModel userViewModel);

        Task<IResult> DeleteUserAsync(int id);

        Task<IResult> AssignRoleAsync(int userId, int roleId);

        Task<IResult> RemoveRoleAsync(int userId, int roleId);

        Task<int?> GetManagerIdByEmailAsync(string email);

        Task<UserSummaryViewModel> GetUserByEmailAsync(string emailAddress);

        Task<string> GetUserRoleAsync(int userId);

        Task<IDataResult<List<ManagerViewModel>>> GetSubordinatesAsync(int managerId);

    }
}
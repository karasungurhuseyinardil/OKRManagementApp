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

        Task<IResult> CreateUserAsync(CreateUserViewModel userViewModel);

        Task<IResult> UpdateUserAsync(int id, UpdateUserViewModel userViewModel);

        Task<IResult> DeleteUserAsync(int id);

        /// <summary>
        /// Replaces a user's password with a generated one and requires them to
        /// choose a new password before the account does anything else. The
        /// temporary password is returned once, for the administrator to pass on;
        /// it is not stored anywhere in readable form.
        /// </summary>
        Task<IDataResult<string>> ResetPasswordAsync(int userId);

        Task<IResult> AssignRoleAsync(int userId, int roleId);

        Task<IResult> RemoveRoleAsync(int userId, int roleId);

        Task<int?> GetManagerIdByEmailAsync(string email);

        Task<UserSummaryViewModel> GetUserByEmailAsync(string emailAddress);

        Task<string> GetUserRoleAsync(int userId);

        Task<IDataResult<List<ManagerViewModel>>> GetSubordinatesAsync(int managerId);

    }
}
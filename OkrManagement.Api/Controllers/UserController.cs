using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OkrManagement.Business.Abstract;
using OkrManagement.Common.Security;
using OkrManagement.ViewModel.User;
using OkrManagement.Core.Utilities.Results;

namespace OkrManagement.Api.Controllers
{
    [ApiController]
    public class UserController : BaseController
    {
        private const long ImportFileLimit = 5 * 1024 * 1024;

        private readonly IUserService _userService;
        private readonly IUserImportService _importService;
        private readonly IInviteService _inviteService;

        public UserController(IUserService userService, IUserImportService importService, IInviteService inviteService)
        {
            _userService = userService;
            _importService = importService;
            _inviteService = inviteService;
        }

        /// <summary>The Excel list to fill in for <see cref="Import"/>.</summary>
        [HttpGet("import/template")]
        [Authorize(Policy = AppPolicies.UsersAdd)]
        public async Task<IActionResult> ImportTemplate()
        {
            var result = await _importService.BuildTemplateAsync();
            if (result is IErrorResult error)
            {
                return StatusCode(error.StatusCode, new { message = Say(error) });
            }

            return File(result.Data,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "kullanici-sablonu.xlsx");
        }

        /// <summary>
        /// Opens every account in an uploaded Excel list, or none: with any
        /// problem the answer is 422 and lists each row and column to fix.
        /// <c>dryRun=true</c> only checks the file.
        /// </summary>
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(UserImportResultViewModel))]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity, Type = typeof(UserImportResultViewModel))]
        [HttpPost("import")]
        [Authorize(Policy = AppPolicies.UsersAdd)]
        [RequestSizeLimit(ImportFileLimit)]
        [RequestFormLimits(MultipartBodyLengthLimit = ImportFileLimit)]
        public async Task<IActionResult> Import(IFormFile? file, [FromQuery] bool dryRun = false)
        {
            if (file is null || file.Length == 0)
            {
                return BadRequest(new { message = Say(OkrManagement.Business.Constants.Messages.ImportFileInvalid) });
            }

            await using var stream = file.OpenReadStream();
            var result = await _importService.ImportAsync(stream, dryRun);

            if (result is IErrorResult error)
            {
                return StatusCode(error.StatusCode, new { message = Say(error) });
            }

            return result.Data.Errors.Count > 0
                ? UnprocessableEntity(new { message = Say(result), data = result.Data })
                : Ok(new { message = Say(result), data = result.Data });
        }

        /// <summary>
        /// One page of users, newest search first. Paged deliberately: the previous
        /// version returned every user in the organization on every call.
        /// </summary>
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(PagedResult<UserViewModel>))]
        [HttpGet("all")]
        [Authorize(Policy = AppPolicies.UsersView)]
        public async Task<IActionResult> GetAllUsers(
            [FromQuery] string? search,
            [FromQuery] int? page,
            [FromQuery] int? pageSize)
        {
            var result = await _userService.GetUsersPageAsync(search, page, pageSize);

            return HandleResult(result);
        }

        /// <summary>Counts for the dashboard, so the client does not download every user to count them.</summary>
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(UserStatsViewModel))]
        [HttpGet("stats")]
        public async Task<IActionResult> GetStats()
        {
            var result = await _userService.GetStatsAsync();

            return HandleData(result);
        }

        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(UserDetailViewModel))]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetUserDetail([FromRoute] int id)
        {
            var result = await _userService.GetUserDetailByIdAsync(id);

            return HandleResult(result);
        }

        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ManagerViewModel))]
        [HttpGet("subordinates/{id}")]
        [Authorize(Policy = AppPolicies.OrganizationTreeView)]
        public async Task<IActionResult> GetSubordinates([FromRoute] int id)
        {
            var result = await _userService.GetSubordinatesAsync(id);
            
            return HandleResult(result);
        }

        /// <summary>
        /// Create a new user (requires ManageUsers permission)
        /// </summary>
        /// <summary>
        /// Create a new user (requires ManageUsers permission)
        /// </summary>
        [HttpPost("create")]
        [Authorize(Policy = AppPolicies.UsersAdd)]
        public async Task<IActionResult> CreateUser([FromBody] CreateUserViewModel userViewModel)
        {
            var result = await _userService.CreateUserAsync(userViewModel);

            return HandleResult(result);
        }

        /// <summary>
        /// Update user (role and active status)
        /// </summary>
        /// <summary>
        /// Update user (role and active status)
        /// </summary>
        [HttpPut("{id}")]
        [Authorize(Policy = AppPolicies.UsersEdit)]
        public async Task<IActionResult> UpdateUser([FromRoute] int id, [FromBody] UpdateUserViewModel userViewModel)
        {
            var result = await _userService.UpdateUserAsync(id, userViewModel);

            return HandleResult(result);
        }

        /// <summary>
        /// Delete user (soft delete)
        /// </summary>
        /// <summary>
        /// Delete user (soft delete)
        /// </summary>
        /// <summary>
        /// Replaces the user's password with a generated one they must change on
        /// their next sign-in. The temporary password comes back once, in this
        /// response, for the administrator to pass on - the API has no mail
        /// channel to send it through.
        /// </summary>
        [HttpPost("{id}/reset-password")]
        [Authorize(Policy = AppPolicies.UsersEdit)]
        public async Task<IActionResult> ResetPassword([FromRoute] int id)
        {
            var result = await _userService.ResetPasswordAsync(id);

            return HandleResult(result);
        }

        /// <summary>
        /// E-mails the user a fresh link to choose their password - for someone
        /// whose invitation never arrived or ran out. Sent in the background.
        /// </summary>
        [HttpPost("{id}/invite")]
        [Authorize(Policy = AppPolicies.UsersEdit)]
        public async Task<IActionResult> Invite([FromRoute] int id)
        {
            var result = await _inviteService.ResendAsync(id);

            return HandleResult(result);
        }

        [HttpDelete("{id}")]
        [Authorize(Policy = AppPolicies.UsersDelete)]
        public async Task<IActionResult> DeleteUser([FromRoute] int id)
        {
            var result = await _userService.DeleteUserAsync(id);

            return HandleResult(result);
        }

        /// <summary>
        /// Assign a role to a user
        /// </summary>
        /// <summary>
        /// Assign a role to a user
        /// </summary>
        // Granting a role is how someone becomes an admin, so it follows the
        // strictest action on the module rather than a plain edit.
        [HttpPost("{userId}/roles/{roleId}")]
        [Authorize(Policy = AppPolicies.UsersDelete)]
        public async Task<IActionResult> AssignRole([FromRoute] int userId, [FromRoute] int roleId)
        {
            var result = await _userService.AssignRoleAsync(userId, roleId);

            return HandleResult(result);
        }

        /// <summary>
        /// Remove a role from a user
        /// </summary>
        /// <summary>
        /// Remove a role from a user
        /// </summary>
        [HttpDelete("{userId}/roles/{roleId}")]
        [Authorize(Policy = AppPolicies.UsersDelete)]
        public async Task<IActionResult> RemoveRole([FromRoute] int userId, [FromRoute] int roleId)
        {
            var result = await _userService.RemoveRoleAsync(userId, roleId);

            return HandleResult(result);
        }
    }
}
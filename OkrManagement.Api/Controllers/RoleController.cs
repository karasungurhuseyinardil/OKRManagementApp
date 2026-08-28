using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OkrManagement.Business.Abstract;
using OkrManagement.Common.Security;
using OkrManagement.ViewModel.Role;
using OkrManagement.Core.Utilities.Results;

namespace OkrManagement.Api.Controllers
{
    [ApiController]
    public class RoleController : BaseController
    {
        private readonly IRoleService _roleService;

        public RoleController(IRoleService roleService)
        {
            _roleService = roleService;
        }

        /// <summary>
        /// Get all roles
        /// </summary>
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(RoleViewModel))]
        [HttpGet]
        public async Task<IActionResult> GetAllRoles()
        {
            var result = await _roleService.GetAllRolesAsync();

            return HandleResult(result);
        }

        /// <summary>
        /// Create a new role (requires ManageRoles permission)
        /// </summary>
        [HttpPost]
        [Authorize(Policy = AppPolicies.ManageRoles)]
        public async Task<IActionResult> CreateRole([FromBody] RoleViewModel roleViewModel)
        {
            var result = await _roleService.CreateRoleAsync(roleViewModel);

            return HandleResult(result);
        }

        /// <summary>
        /// Update a role (requires ManageRoles permission)
        /// </summary>
        [HttpPut("{id}")]
        [Authorize(Policy = AppPolicies.ManageRoles)]
        public async Task<IActionResult> UpdateRole([FromRoute] int id, [FromBody] RoleViewModel roleViewModel)
        {
            var result = await _roleService.UpdateRoleAsync(id, roleViewModel);

            return HandleResult(result);
        }

        /// <summary>
        /// Delete a role (requires ManageRoles permission)
        /// </summary>
        [HttpDelete("{id}")]
        [Authorize(Policy = AppPolicies.ManageRoles)]
        public async Task<IActionResult> DeleteRole([FromRoute] int id)
        {
            var result = await _roleService.DeleteRoleAsync(id);

            return HandleResult(result);
        }
    }
}

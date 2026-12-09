using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OkrManagement.Business.Abstract;
using OkrManagement.Common.Security;
using OkrManagement.ViewModel.Department;
using OkrManagement.Core.Utilities.Results;

namespace OkrManagement.Api.Controllers
{
    [ApiController]
    public class DepartmentController : BaseController
    {
        private readonly IDepartmentService _departmentService;

        public DepartmentController(IDepartmentService departmentService)
        {
            _departmentService = departmentService;
        }

        /// <summary>
        /// Get all departments
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetAllDepartments()
        {
            var result = await _departmentService.GetAllDepartmentsAsync();

            return HandleResult(result);
        }

        /// <summary>
        /// Create a new department
        /// </summary>
        [HttpPost]
        [Authorize(Policy = AppPolicies.DepartmentsAdd)]
        public async Task<IActionResult> CreateDepartment([FromBody] DepartmentViewModel departmentViewModel)
        {
            var result = await _departmentService.CreateDepartmentAsync(departmentViewModel);

            return HandleResult(result);
        }

        /// <summary>
        /// Update a department
        /// </summary>
        [HttpPut("{id}")]
        [Authorize(Policy = AppPolicies.DepartmentsEdit)]
        public async Task<IActionResult> UpdateDepartment(int id, [FromBody] DepartmentViewModel departmentViewModel)
        {
            var result = await _departmentService.UpdateDepartmentAsync(id, departmentViewModel);

            return HandleResult(result);
        }

        /// <summary>
        /// Choose who runs a department, or with a null user, that nobody does.
        /// </summary>
        [HttpPut("{id}/manager")]
        [Authorize(Policy = AppPolicies.DepartmentsEdit)]
        public async Task<IActionResult> SetDepartmentManager(int id, [FromBody] DepartmentManagerViewModel body)
        {
            var result = await _departmentService.SetDepartmentManagerAsync(id, body.UserId);

            return HandleResult(result);
        }

        /// <summary>
        /// Delete a department
        /// </summary>
        [HttpDelete("{id}")]
        [Authorize(Policy = AppPolicies.DepartmentsDelete)]
        public async Task<IActionResult> DeleteDepartment(int id)
        {
            var result = await _departmentService.DeleteDepartmentAsync(id);

            return HandleResult(result);
        }
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OkrManagement.Business.Abstract;
using OkrManagement.Common.Security;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.ViewModel.Objective;

namespace OkrManagement.Api.Controllers
{
    [ApiController]
    public class OkrObjectiveController : BaseController
    {
        private readonly IOkrObjectiveService _objectiveService;

        public OkrObjectiveController(IOkrObjectiveService objectiveService)
        {
            _objectiveService = objectiveService;
        }

        [HttpPost("create")] //Normal kullanıcılar için Okr Ekleme İşlemi
        [Authorize]
        public async Task<IActionResult> CreateObjective([FromBody] AddOkrObjectiveViewModel objectiveViewModel)
        {
            var result = await _objectiveService.CreateObjectiveAsync(objectiveViewModel);

            return HandleResult(result);
        }

        /// <summary>
        /// Copies the caller's unfinished objectives from one cycle into another,
        /// key results included, with progress starting over.
        /// </summary>
        [HttpPost("carry-over")]
        [Authorize]
        public async Task<IActionResult> CarryOverObjectives([FromBody] CarryOverObjectivesViewModel model)
        {
            var result = await _objectiveService.CarryOverObjectivesAsync(model);

            return HandleResult(result);
        }

        [HttpPost("departmentObjectiveCreate")] // Departman Yöneticileri için Okr Ekleme İşlemi
        [Authorize(Policy = AppPolicies.TeamOkrsAdd)]
        public async Task<IActionResult> CreateDepartmentObjective([FromBody] AddDepartmentOkrObjectiveViewModel objectiveViewModel)
        {
            var result = await _objectiveService.CreateDepartmanObjectiveAsync(objectiveViewModel);

            return HandleResult(result);
        }

        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(OkrObjectiveViewModel))]
        [HttpGet("{userId}")]
        [Authorize]
        public async Task<IActionResult> GetOkrObjectivesByUserId([FromRoute] int userId, [FromQuery] int? periodId)
        {
            var result = await _objectiveService.GetOkrObjectivesByUserIdAsync(userId, periodId);

            return HandleData(result);
        }

        [HttpPut("{id}")] //Normal kullanıcılar için Okr Düzenleme İşlemi
        [Authorize]
        public async Task<IActionResult> UpdateObjective([FromBody] UpdateOkrObjectiveViewModel objectiveViewModel, [FromRoute] int id)
        {
            var result = await _objectiveService.UpdateOkrObjectiveAsync(objectiveViewModel, id);

            return HandleResult(result);
        }

        [HttpPut("departmentObjectivePut/{id}")]  // Departman Yöneticileri için Okr Düzenleme İşlemi
        [Authorize(Policy = AppPolicies.TeamOkrsEdit)]
        public async Task<IActionResult> UpdateDepartmentOkrObjective([FromBody] UpdateDepartmentOkrObjectiveViewModel objectiveViewModel, [FromRoute] int id)
        {
            var result = await _objectiveService.UpdateDepartmentOkrObjectiveAsync(objectiveViewModel, id);

            return HandleResult(result);
        }

        [HttpDelete("{id}")]
        [Authorize]
        public async Task<IActionResult> DeleteObjective([FromRoute] int id)
        {
            var result = await _objectiveService.DeleteObjectiveAsync(id);

            return HandleResult(result);
        }
    }
}
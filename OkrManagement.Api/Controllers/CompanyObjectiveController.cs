using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OkrManagement.Business.Abstract;
using OkrManagement.Common.Security;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.ViewModel.CompanyObjective;


namespace OkrManagement.Api.Controllers
{

    [ApiController]
    public class CompanyObjectiveController : BaseController
    {
        private readonly ICompanyObjectiveService _companyObjectiveService;

        public CompanyObjectiveController(ICompanyObjectiveService companyObjectiveService)
        {
            _companyObjectiveService = companyObjectiveService;
        }

        [HttpPost("add")]
        [Authorize(Policy = AppPolicies.ManageCompanyOkrs)]
        public async Task<IActionResult> CreateCompanyObjective([FromBody] AddCompanyObjectiveViewModel companyObjectiveViewModel)
        {
            var result = await _companyObjectiveService.CreateCompanyObjectiveAsync(companyObjectiveViewModel);

            return HandleResult(result);
        }

        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(CompanyObjectiveViewModel))]
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetAllCompanyObjectives([FromQuery] int? periodId)
        {
            var result = await _companyObjectiveService.GetAllCompanyObjectivesAsync(periodId);

            return HandleData(result);
        }

        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(CompanyObjectiveDetailViewModel))]
        [HttpGet("{id}")]
        [Authorize]
        public async Task<IActionResult> GetCompanyObjectiveWithOkrObjectives([FromRoute] int id)
        {
            var result = await _companyObjectiveService.GetCompanyObjectiveWithOkrObjectivesAsync(id);

            return HandleData(result);
        }

        [HttpPut("{id}")]
        [Authorize(Policy = AppPolicies.ManageCompanyOkrs)]
        public async Task<IActionResult> UpdateCompanyObjective([FromBody] UpdateCompanyObjectiveViewModel companyObjectiveViewModel, [FromRoute] int id)
        {
            var result = await _companyObjectiveService.UpdateCompanyObjectiveAsync(companyObjectiveViewModel, id);

            return HandleResult(result);
        }

        [HttpDelete("{id}")]
        [Authorize(Policy = AppPolicies.ManageCompanyOkrs)]
        public async Task<IActionResult> DeleteCompanyObjective([FromRoute] int id)
        {
            var result = await _companyObjectiveService.DeleteCompanyObjectiveAsync(id);

            return HandleResult(result);
        }
    }
}
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OkrManagement.Business.Abstract;
using OkrManagement.Common.Security;
using OkrManagement.ViewModel.Company;

namespace OkrManagement.Api.Controllers
{
    /// <summary>
    /// The companies using the system. Only a platform administrator creates or
    /// changes them; anyone else sees just their own.
    /// </summary>
    [ApiController]
    public class CompanyController : BaseController
    {
        private readonly ICompanyService _companyService;

        public CompanyController(ICompanyService companyService)
        {
            _companyService = companyService;
        }

        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<CompanyViewModel>))]
        [HttpGet]
        public async Task<IActionResult> GetAll() => HandleData(await _companyService.GetAllAsync());

        [HttpPost]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Create([FromBody] SaveCompanyViewModel model) =>
            HandleData(await _companyService.CreateAsync(model));

        [HttpPut("{id}")]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Update([FromRoute] int id, [FromBody] SaveCompanyViewModel model) =>
            HandleResult(await _companyService.UpdateAsync(id, model));
    }
}

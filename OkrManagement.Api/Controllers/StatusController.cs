using Microsoft.AspNetCore.Mvc;
using OkrManagement.Business.Abstract;
using OkrManagement.ViewModel.Status;

namespace OkrManagement.Api.Controllers
{
    [ApiController]
    public class StatusController : BaseController
    {
        private readonly IStatusService _statusService;

        public StatusController(IStatusService statusService)
        {
            _statusService = statusService;
        }

        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(StatusViewModel))]
        [HttpGet]
        public async Task<IActionResult> GetAllStatuses()
        {
            var result = await _statusService.GetAllStatusesAsync();

            return HandleResult(result);
        }
    }
}
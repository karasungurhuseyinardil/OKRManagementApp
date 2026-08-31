using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OkrManagement.Business.Abstract;
using OkrManagement.Common.Security;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.ViewModel.Report;

namespace OkrManagement.Api.Controllers
{
    [ApiController]
    [Authorize(Policy = AppPolicies.ReportsView)]
    public class ReportController : BaseController
    {
        private readonly IReportService _reportService;

        public ReportController(IReportService reportService)
        {
            _reportService = reportService;
        }

        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(PeriodReportViewModel))]
        [HttpGet("period/{periodId}")]
        public async Task<IActionResult> GetPeriodReport([FromRoute] int periodId)
        {
            var result = await _reportService.GetPeriodReportAsync(periodId);

            return HandleData(result);
        }

        /// <summary>The same report as a CSV file.</summary>
        [HttpGet("period/{periodId}/export")]
        public async Task<IActionResult> ExportPeriodReport([FromRoute] int periodId)
        {
            var result = await _reportService.ExportPeriodReportAsync(periodId);

            if (result is IErrorResult error)
            {
                return StatusCode(error.StatusCode, new { message = error.Message });
            }

            return File(result.Data.Content, "text/csv", result.Data.FileName);
        }
    }
}

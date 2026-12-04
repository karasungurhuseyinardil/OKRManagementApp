using Microsoft.AspNetCore.Mvc;
using OkrManagement.Business.Abstract;
using OkrManagement.ViewModel.Dashboard;

namespace OkrManagement.Api.Controllers
{
    /// <summary>
    /// The figures the web and mobile dashboards draw. Any signed-in user may
    /// call these; which scope they may read is decided per request, so a user
    /// sees their own objectives, a manager their team, and the Reports
    /// permission the whole company.
    /// </summary>
    /// <remarks>
    /// Every endpoint takes <c>periodId</c> (the current period when left out),
    /// <c>scope</c> (<c>me</c>, <c>team</c>, <c>department</c>, <c>company</c>),
    /// and optionally <c>userId</c> or <c>departmentId</c> to look at someone
    /// else's.
    /// </remarks>
    [ApiController]
    public class DashboardController : BaseController
    {
        private readonly IDashboardService _dashboardService;

        public DashboardController(IDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(DashboardSummaryViewModel))]
        [HttpGet("summary")]
        public async Task<IActionResult> GetSummary([FromQuery] DashboardQuery query) =>
            HandleData(await _dashboardService.GetSummaryAsync(query));

        /// <summary>The burn-up: actual against expected, a point a week.</summary>
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(DashboardTrendViewModel))]
        [HttpGet("trend")]
        public async Task<IActionResult> GetTrend([FromQuery] DashboardQuery query) =>
            HandleData(await _dashboardService.GetTrendAsync(query));

        /// <summary>The scope split by department or by person.</summary>
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(DashboardBreakdownViewModel))]
        [HttpGet("breakdown")]
        public async Task<IActionResult> GetBreakdown([FromQuery] DashboardQuery query, [FromQuery] string by = "department") =>
            HandleData(await _dashboardService.GetBreakdownAsync(query, by));

        /// <summary>Key results that are behind, and those that are due.</summary>
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(DashboardAttentionViewModel))]
        [HttpGet("attention")]
        public async Task<IActionResult> GetAttention([FromQuery] DashboardQuery query) =>
            HandleData(await _dashboardService.GetAttentionAsync(query));

        /// <summary>Company objectives, the objectives that feed them, and their key results.</summary>
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(DashboardAlignmentViewModel))]
        [HttpGet("alignment")]
        public async Task<IActionResult> GetAlignment([FromQuery] int? periodId) =>
            HandleData(await _dashboardService.GetAlignmentAsync(periodId));
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OkrManagement.Business.Abstract;
using OkrManagement.Common.Enum;
using OkrManagement.Common.Security;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.ViewModel.AuditLog;

namespace OkrManagement.Api.Controllers
{
    /// <summary>
    /// Read-only. Nothing writes to the log through HTTP: entries are recorded by
    /// the managers that perform the actions.
    /// </summary>
    [ApiController]
    [Authorize(Policy = AppPolicies.ViewAuditLogs)]
    public class AuditLogController : BaseController
    {
        private readonly IAuditLogService _auditLogService;

        public AuditLogController(IAuditLogService auditLogService)
        {
            _auditLogService = auditLogService;
        }

        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(PagedResult<AuditLogViewModel>))]
        [HttpGet]
        public async Task<IActionResult> GetAuditLogs(
            [FromQuery] AuditAction? action,
            [FromQuery] string? search,
            [FromQuery] int? page,
            [FromQuery] int? pageSize)
        {
            var result = await _auditLogService.GetPageAsync(action, search, page, pageSize);

            return HandleResult(result);
        }
    }
}

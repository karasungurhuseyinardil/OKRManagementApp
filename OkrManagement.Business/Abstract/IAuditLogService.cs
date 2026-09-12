using OkrManagement.Common.Enum;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.ViewModel.AuditLog;

namespace OkrManagement.Business.Abstract
{
    public interface IAuditLogService
    {
        /// <summary>
        /// Records something that happened, attributing it to the current caller.
        /// Never throws: an action is not undone because its record failed.
        /// </summary>
        Task RecordAsync(AuditAction action, string entityType, int? entityId, string summaryKey,
            object?[]? summaryArgs = null);

        Task<IDataResult<PagedResult<AuditLogViewModel>>> GetPageAsync(AuditAction? action, string? search, int? page, int? pageSize);
    }
}

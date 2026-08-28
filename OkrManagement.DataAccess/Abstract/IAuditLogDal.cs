using OkrManagement.Common.Enum;
using OkrManagement.Core.DataAccess.Abstract;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.AuditLog;

namespace OkrManagement.DataAccess.Abstract
{
    public interface IAuditLogDal : IEntityRepository<AuditLog>
    {
        /// <summary>
        /// One page of the log, newest first, optionally narrowed to one action
        /// or to rows whose actor or summary contains the search term.
        /// </summary>
        Task<PagedResult<AuditLogViewModel>> GetPageAsync(AuditAction? action, string? search, int page, int pageSize);
    }
}

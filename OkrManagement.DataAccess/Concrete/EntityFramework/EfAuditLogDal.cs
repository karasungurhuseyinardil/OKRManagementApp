using Microsoft.EntityFrameworkCore;
using OkrManagement.Common.Enum;
using OkrManagement.Core.DataAccess.Concrete.EntityFramework;
using OkrManagement.Core.Utilities;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.DataAccess.Concrete.Context;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.AuditLog;

namespace OkrManagement.DataAccess.Concrete.EntityFramework
{
    public class EfAuditLogDal : EfEntityRepositoryBase<AuditLog, OkrManagementContext>, IAuditLogDal
    {
        private readonly OkrManagementContext _context;

        public EfAuditLogDal(OkrManagementContext context) : base(context)
        {
            _context = context;
        }

        public async Task<PagedResult<AuditLogViewModel>> GetPageAsync(AuditAction? action, string? search, int page, int pageSize)
        {
            var query = _context.AuditLogs.AsNoTracking().AsQueryable();

            if (action.HasValue)
            {
                query = query.Where(a => a.Action == action.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                // Folded the same way the stored copy was, so "Şifre" and "sifre"
                // reach the same rows - see SearchNormalizer.
                var term = SearchNormalizer.Normalize(search);

                query = query.Where(a => a.NormalizedSearch.Contains(term));
            }

            var totalCount = await query.CountAsync();

            var items = await query
                // Newest first, with the id as a tiebreaker: several records can
                // share a timestamp when one action writes more than one.
                .OrderByDescending(a => a.CreatedDate)
                .ThenByDescending(a => a.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(a => new AuditLogViewModel
                {
                    Id = a.Id,
                    ActorUserId = a.ActorUserId,
                    ActorEmail = a.ActorEmail,
                    Action = (int)a.Action,
                    // Named by the reader's language in the business layer; the
                    // enum name is the fallback when a name is missing.
                    ActionName = a.Action.ToString(),
                    EntityType = a.EntityType,
                    EntityId = a.EntityId,
                    Summary = a.Summary,
                    SummaryKey = a.SummaryKey,
                    SummaryArgs = a.SummaryArgs,
                    CreatedDate = a.CreatedDate
                })
                .ToListAsync();

            return new PagedResult<AuditLogViewModel>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }
    }
}

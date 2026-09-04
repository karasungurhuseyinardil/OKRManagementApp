using Microsoft.Extensions.Logging;
using System.Net;
using OkrManagement.Business.Abstract;
using OkrManagement.Business.Constants;
using OkrManagement.Common.Enum;
using OkrManagement.Core.Abstractions;
using OkrManagement.Core.Utilities;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.AuditLog;

namespace OkrManagement.Business.Concrete
{
    public class AuditLogManager : IAuditLogService
    {
        private readonly IAuditLogDal _auditLogDal;
        private readonly ICurrentUserService _currentUser;
        private readonly ILogger<AuditLogManager> _logger;

        public AuditLogManager(IAuditLogDal auditLogDal, ICurrentUserService currentUser,
            ILogger<AuditLogManager> logger)
        {
            _auditLogDal = auditLogDal;
            _currentUser = currentUser;
            _logger = logger;
        }

        public async Task RecordAsync(AuditAction action, string entityType, int? entityId, string summary)
        {
            try
            {
                await _auditLogDal.AddAsync(new AuditLog
                {
                    ActorUserId = _currentUser.UserId > 0 ? _currentUser.UserId : null,
                    ActorEmail = _currentUser.Email,
                    Action = action,
                    EntityType = entityType,
                    EntityId = entityId,
                    Summary = summary,
                    NormalizedSearch = SearchNormalizer.Combine(summary, _currentUser.Email, entityType),
                    CreatedDate = DateTime.UtcNow,
                    IsActive = true
                });
            }
            catch (Exception ex)
            {
                // The action itself already happened. Failing the caller's request
                // over its record would trade a working change for no change and
                // no record; a loud log is the better trade.
                _logger.LogError(ex, "Recording a {Action} audit entry failed.", action);
            }
        }

        public async Task<IDataResult<PagedResult<AuditLogViewModel>>> GetPageAsync(
            AuditAction? action, string? search, int? page, int? pageSize)
        {
            try
            {
                var (normalizedPage, normalizedPageSize) = PagedResult<AuditLogViewModel>.Normalize(page, pageSize);

                var logs = await _auditLogDal.GetPageAsync(action, search, normalizedPage, normalizedPageSize);

                return new SuccessDataResult<PagedResult<AuditLogViewModel>>(logs, Messages.AuditLogsListed);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AuditLogManager.GetPageAsync failed.");
                return new ErrorDataResult<PagedResult<AuditLogViewModel>>(
                    Messages.AuditLogsFailedListed, (int)HttpStatusCode.InternalServerError);
            }
        }
    }
}

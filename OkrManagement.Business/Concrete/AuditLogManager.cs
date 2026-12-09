using Microsoft.Extensions.Logging;
using System.Net;
using OkrManagement.Business.Abstract;
using OkrManagement.Business.Constants;
using OkrManagement.Common.Enum;
using OkrManagement.Core.Abstractions;
using OkrManagement.Core.Localization;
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
        private readonly IMessageLocalizer _localizer;
        private readonly ILogger<AuditLogManager> _logger;

        public AuditLogManager(IAuditLogDal auditLogDal, ICurrentUserService currentUser,
            IMessageLocalizer localizer, ILogger<AuditLogManager> logger)
        {
            _auditLogDal = auditLogDal;
            _currentUser = currentUser;
            _localizer = localizer;
            _logger = logger;
        }

        /// <summary>What the action column says, in the reader's language.</summary>
        private static readonly Dictionary<AuditAction, string> ActionKeys = new()
        {
            [AuditAction.UserCreated] = AuditMessages.ActionUserCreated,
            [AuditAction.UserUpdated] = AuditMessages.ActionUserUpdated,
            [AuditAction.UserDeactivated] = AuditMessages.ActionUserDeactivated,
            [AuditAction.UserReactivated] = AuditMessages.ActionUserReactivated,
            [AuditAction.UserDeleted] = AuditMessages.ActionUserDeleted,
            [AuditAction.RoleAssigned] = AuditMessages.ActionRoleAssigned,
            [AuditAction.RoleRemoved] = AuditMessages.ActionRoleRemoved,
            [AuditAction.RoleCreated] = AuditMessages.ActionRoleCreated,
            [AuditAction.RoleUpdated] = AuditMessages.ActionRoleUpdated,
            [AuditAction.RoleDeleted] = AuditMessages.ActionRoleDeleted,
            [AuditAction.ObjectiveDeleted] = AuditMessages.ActionObjectiveDeleted,
            [AuditAction.CompanyObjectiveDeleted] = AuditMessages.ActionCompanyObjectiveDeleted,
            [AuditAction.KeyResultDeleted] = AuditMessages.ActionKeyResultDeleted,
            [AuditAction.PeriodCurrentChanged] = AuditMessages.ActionPeriodCurrentChanged,
            [AuditAction.PeriodDeleted] = AuditMessages.ActionPeriodDeleted,
            [AuditAction.ObjectivesCarriedOver] = AuditMessages.ActionObjectivesCarriedOver,
            [AuditAction.PeriodClosed] = AuditMessages.ActionPeriodClosed,
            [AuditAction.PeriodReopened] = AuditMessages.ActionPeriodReopened,
            [AuditAction.PasswordChanged] = AuditMessages.ActionPasswordChanged,
            [AuditAction.PasswordReset] = AuditMessages.ActionPasswordReset,
            [AuditAction.PasswordResetByEmail] = AuditMessages.ActionPasswordResetByEmail,
            [AuditAction.DepartmentManagerChanged] = AuditMessages.ActionDepartmentManagerChanged
        };

        public async Task RecordAsync(AuditAction action, string entityType, int? entityId, string summaryKey,
            object?[]? summaryArgs = null)
        {
            try
            {
                // The row keeps the key and its values, so the log reads in the
                // language of whoever opens it - years after the action.
                var turkish = _localizer.Render(summaryKey, summaryArgs, AppLanguage.Turkish);
                var english = _localizer.Render(summaryKey, summaryArgs, AppLanguage.English);

                await _auditLogDal.AddAsync(new AuditLog
                {
                    ActorUserId = _currentUser.UserId > 0 ? _currentUser.UserId : null,
                    ActorEmail = _currentUser.Email,
                    Action = action,
                    EntityType = entityType,
                    EntityId = entityId,
                    Summary = turkish,
                    SummaryKey = summaryKey,
                    SummaryArgs = MessageArgs.Encode(summaryArgs),
                    // Both wordings are folded in, so a search finds the row
                    // whichever language the person searching is thinking in.
                    NormalizedSearch = SearchNormalizer.Combine(
                        turkish, english, _currentUser.Email, entityType),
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

        /// <summary>
        /// Words one entry for whoever is reading the log. A row recorded before
        /// the keys were kept kept its sentence, and keeps it.
        /// </summary>
        private void Word(AuditLogViewModel entry)
        {
            if (ActionKeys.TryGetValue((AuditAction)entry.Action, out var actionKey))
            {
                entry.ActionName = _localizer.Render(actionKey);
            }

            if (!string.IsNullOrWhiteSpace(entry.SummaryKey))
            {
                entry.Summary = _localizer.Render(entry.SummaryKey, MessageArgs.Decode(entry.SummaryArgs));
            }
        }

        public async Task<IDataResult<PagedResult<AuditLogViewModel>>> GetPageAsync(
            AuditAction? action, string? search, int? page, int? pageSize)
        {
            try
            {
                var (normalizedPage, normalizedPageSize) = PagedResult<AuditLogViewModel>.Normalize(page, pageSize);

                var logs = await _auditLogDal.GetPageAsync(action, search, normalizedPage, normalizedPageSize);

                foreach (var entry in logs.Items)
                {
                    Word(entry);
                }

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

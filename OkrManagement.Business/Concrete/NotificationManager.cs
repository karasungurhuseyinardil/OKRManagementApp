using Microsoft.Extensions.Logging;
using System.Net;
using OkrManagement.Business.Abstract;
using OkrManagement.Business.Constants;
using OkrManagement.Common.Enum;
using OkrManagement.Core.Abstractions;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.Notification;

namespace OkrManagement.Business.Concrete
{
    public class NotificationManager : INotificationService
    {
        private readonly INotificationDal _notificationDal;
        private readonly IKeyResultDal _keyResultDal;
        private readonly ICurrentUserService _currentUser;
        private readonly ILogger<NotificationManager> _logger;

        public NotificationManager(INotificationDal notificationDal, IKeyResultDal keyResultDal,
            ICurrentUserService currentUser, ILogger<NotificationManager> logger)
        {
            _notificationDal = notificationDal;
            _keyResultDal = keyResultDal;
            _currentUser = currentUser;
            _logger = logger;
        }

        public async Task<IDataResult<List<NotificationViewModel>>> GetMineAsync(bool unreadOnly = false, int take = 50)
        {
            var userId = _currentUser.UserId;
            if (userId <= 0)
            {
                return new ErrorDataResult<List<NotificationViewModel>>(Messages.NotAuthorized, (int)HttpStatusCode.Unauthorized);
            }

            try
            {
                // Clamped so a client cannot ask for the whole table.
                var limit = Math.Clamp(take, 1, 100);

                var notifications = await _notificationDal.GetForUserAsync(userId, unreadOnly, limit);

                return new SuccessDataResult<List<NotificationViewModel>>(notifications, Messages.NotificationsListed);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "NotificationManager.GetMineAsync failed for user {UserId}.", userId);
                return new ErrorDataResult<List<NotificationViewModel>>(Messages.NotificationsFailedListed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IDataResult<int>> GetMyUnreadCountAsync()
        {
            var userId = _currentUser.UserId;
            if (userId <= 0)
            {
                return new ErrorDataResult<int>(Messages.NotAuthorized, (int)HttpStatusCode.Unauthorized);
            }

            try
            {
                return new SuccessDataResult<int>(await _notificationDal.CountUnreadAsync(userId), Messages.NotificationsListed);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "NotificationManager.GetMyUnreadCountAsync failed for user {UserId}.", userId);
                return new ErrorDataResult<int>(default, Messages.NotificationsFailedListed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IResult> MarkAsReadAsync(int notificationId)
        {
            try
            {
                var notification = await _notificationDal.GetAsync(n => n.Id == notificationId);
                if (notification is null)
                {
                    return new ErrorResult(Messages.NotificationNotFound, (int)HttpStatusCode.NotFound);
                }

                // A notification is addressed to one person; nobody else acts on it,
                // not even an admin.
                if (notification.UserId != _currentUser.UserId)
                {
                    return new ErrorResult(Messages.NotAuthorized, (int)HttpStatusCode.Forbidden);
                }

                if (!notification.IsRead)
                {
                    notification.IsRead = true;
                    notification.ReadDate = DateTime.UtcNow;
                    await _notificationDal.UpdateAsync(notification);
                }

                return new SuccessResult(Messages.NotificationRead);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "NotificationManager.MarkAsReadAsync failed for notification {NotificationId}.", notificationId);
                return new ErrorResult(Messages.NotificationsFailedListed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IResult> MarkAllAsReadAsync()
        {
            var userId = _currentUser.UserId;
            if (userId <= 0)
            {
                return new ErrorResult(Messages.NotAuthorized, (int)HttpStatusCode.Unauthorized);
            }

            try
            {
                await _notificationDal.MarkAllReadAsync(userId);
                return new SuccessResult(Messages.NotificationRead);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "NotificationManager.MarkAllAsReadAsync failed for user {UserId}.", userId);
                return new ErrorResult(Messages.NotificationsFailedListed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public Task NotifyAsync(int userId, NotificationType type, string message, string? link = null, int? referenceId = null) =>
            NotifyManyAsync([userId], type, message, link, referenceId);

        public async Task NotifyManyAsync(IEnumerable<int> userIds, NotificationType type, string message,
            string? link = null, int? referenceId = null)
        {
            var recipients = userIds.Where(id => id > 0).Distinct().ToList();
            if (recipients.Count == 0)
            {
                return;
            }

            try
            {
                await _notificationDal.AddRangeAsync(recipients.Select(userId => new Notification
                {
                    UserId = userId,
                    Type = type,
                    Message = message,
                    Link = link,
                    ReferenceId = referenceId,
                    IsRead = false,
                    CreatedDate = DateTime.UtcNow,
                    IsActive = true
                }));
            }
            catch (Exception ex)
            {
                // Telling someone about a change is secondary to making it. A
                // failure here must not roll back the action that triggered it.
                _logger.LogError(ex, "Filing a {Type} notification failed.", type);
            }
        }

        public async Task<int> GenerateDueSoonNotificationsAsync(int withinDays = 7)
        {
            var deadline = DateTime.UtcNow.AddDays(withinDays);

            var dueSoon = await _keyResultDal.GetAllAsync(kr =>
                kr.IsActive &&
                kr.TargetDate <= deadline &&
                kr.TargetDate >= DateTime.UtcNow &&
                (kr.Progress ?? 0) < 100);

            if (dueSoon.Count == 0)
            {
                return 0;
            }

            // One notification per key result, ever. ReferenceId is what makes a
            // daily run idempotent rather than a daily nag.
            var keyResultIds = dueSoon.Select(kr => kr.Id).ToList();

            var alreadyNotified = (await _notificationDal.GetAllAsync(n =>
                    n.Type == NotificationType.KeyResultDueSoon &&
                    n.ReferenceId != null &&
                    keyResultIds.Contains(n.ReferenceId.Value)))
                .Select(n => n.ReferenceId!.Value)
                .ToHashSet();

            var pending = dueSoon.Where(kr => !alreadyNotified.Contains(kr.Id)).ToList();
            if (pending.Count == 0)
            {
                return 0;
            }

            await _notificationDal.AddRangeAsync(pending.Select(keyResult => new Notification
            {
                UserId = keyResult.OwnerId,
                Type = NotificationType.KeyResultDueSoon,
                Message = $"\"{keyResult.Title}\" key result'ının hedef tarihi yaklaşıyor ({keyResult.TargetDate:dd.MM.yyyy}).",
                Link = "/my-okrs",
                ReferenceId = keyResult.Id,
                IsRead = false,
                CreatedDate = DateTime.UtcNow,
                IsActive = true
            }));

            _logger.LogInformation("Filed {Count} due-soon key result notifications.", pending.Count);

            return pending.Count;
        }
    }
}

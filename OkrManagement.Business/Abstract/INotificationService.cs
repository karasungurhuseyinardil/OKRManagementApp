using OkrManagement.Common.Enum;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.ViewModel.Notification;

namespace OkrManagement.Business.Abstract
{
    public interface INotificationService
    {
        /// <summary>The caller's own notifications. There is no way to read anyone else's.</summary>
        Task<IDataResult<List<NotificationViewModel>>> GetMineAsync(bool unreadOnly = false, int take = 50);

        Task<IDataResult<int>> GetMyUnreadCountAsync();

        Task<IResult> MarkAsReadAsync(int notificationId);

        Task<IResult> MarkAllAsReadAsync();

        /// <summary>
        /// Files a notification for one user. Called by other managers when
        /// something happens that a person should hear about.
        /// </summary>
        Task NotifyAsync(int userId, NotificationType type, string messageKey,
            object?[]? messageArgs = null, string? link = null, int? referenceId = null);

        /// <summary>Same, for several recipients of the same event.</summary>
        Task NotifyManyAsync(IEnumerable<int> userIds, NotificationType type, string messageKey,
            object?[]? messageArgs = null, string? link = null, int? referenceId = null);

        /// <summary>
        /// Files a notification for every key result due within the given number of
        /// days that does not already have one. Idempotent, so it can run daily.
        /// Returns how many were created.
        /// </summary>
        Task<int> GenerateDueSoonNotificationsAsync(int withinDays = 7);
    }
}

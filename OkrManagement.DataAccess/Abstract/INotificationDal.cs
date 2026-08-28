using OkrManagement.Core.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.Notification;

namespace OkrManagement.DataAccess.Abstract
{
    public interface INotificationDal : IEntityRepository<Notification>
    {
        /// <summary>One user's notifications, unread first then newest first.</summary>
        Task<List<NotificationViewModel>> GetForUserAsync(int userId, bool unreadOnly, int take);

        Task<int> CountUnreadAsync(int userId);

        /// <summary>Marks everything unread as read. Returns how many rows changed.</summary>
        Task<int> MarkAllReadAsync(int userId);

        /// <summary>Adds several notifications in one round trip.</summary>
        Task AddRangeAsync(IEnumerable<Notification> notifications);
    }
}

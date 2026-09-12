using Microsoft.EntityFrameworkCore;
using OkrManagement.Core.DataAccess.Concrete.EntityFramework;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.DataAccess.Concrete.Context;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.Notification;

namespace OkrManagement.DataAccess.Concrete.EntityFramework
{
    public class EfNotificationDal : EfEntityRepositoryBase<Notification, OkrManagementContext>, INotificationDal
    {
        private readonly OkrManagementContext _context;

        public EfNotificationDal(OkrManagementContext context) : base(context)
        {
            _context = context;
        }

        public async Task<List<NotificationViewModel>> GetForUserAsync(int userId, bool unreadOnly, int take)
        {
            var query = _context.Notifications
                .AsNoTracking()
                .Where(n => n.UserId == userId && n.IsActive);

            if (unreadOnly)
            {
                query = query.Where(n => !n.IsRead);
            }

            return await query
                .OrderBy(n => n.IsRead)
                .ThenByDescending(n => n.CreatedDate)
                .Take(take)
                .Select(n => new NotificationViewModel
                {
                    Id = n.Id,
                    Type = (int)n.Type,
                    Message = n.Message,
                    MessageKey = n.MessageKey,
                    MessageArgs = n.MessageArgs,
                    Link = n.Link,
                    IsRead = n.IsRead,
                    CreatedDate = n.CreatedDate
                })
                .ToListAsync();
        }

        public async Task<int> CountUnreadAsync(int userId) =>
            await _context.Notifications.CountAsync(n => n.UserId == userId && n.IsActive && !n.IsRead);

        public async Task<int> MarkAllReadAsync(int userId)
        {
            var unread = await _context.Notifications
                .Where(n => n.UserId == userId && n.IsActive && !n.IsRead)
                .ToListAsync();

            foreach (var notification in unread)
            {
                notification.IsRead = true;
                notification.ReadDate = DateTime.UtcNow;
            }

            if (unread.Count > 0)
            {
                await _context.SaveChangesAsync();
            }

            return unread.Count;
        }

        public async Task AddRangeAsync(IEnumerable<Notification> notifications)
        {
            await _context.Notifications.AddRangeAsync(notifications);
            await _context.SaveChangesAsync();
        }
    }
}

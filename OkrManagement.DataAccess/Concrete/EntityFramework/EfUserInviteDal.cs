using Microsoft.EntityFrameworkCore;
using OkrManagement.Core.DataAccess.Concrete.EntityFramework;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.DataAccess.Concrete.Context;
using OkrManagement.Entity.Concrete;

namespace OkrManagement.DataAccess.Concrete.EntityFramework
{
    public class EfUserInviteDal : EfEntityRepositoryBase<UserInvite, OkrManagementContext>, IUserInviteDal
    {
        private readonly OkrManagementContext _context;

        public EfUserInviteDal(OkrManagementContext context) : base(context)
        {
            _context = context;
        }

        public async Task<List<UserInvite>> GetDueAsync(DateTime now, int take) =>
            await _context.UserInvites
                .Where(i => i.SentDate == null && i.Attempts < UserInvite.MaxAttempts && i.NextAttemptDate <= now)
                .OrderBy(i => i.NextAttemptDate).ThenBy(i => i.Id)
                .Take(take)
                .ToListAsync();

        public async Task<DateTime?> GetNextDueDateAsync() =>
            await _context.UserInvites
                .Where(i => i.SentDate == null && i.Attempts < UserInvite.MaxAttempts)
                .OrderBy(i => i.NextAttemptDate)
                .Select(i => (DateTime?)i.NextAttemptDate)
                .FirstOrDefaultAsync();

        public async Task QueueAsync(IReadOnlyCollection<int> userIds, string language, DateTime now)
        {
            if (userIds.Count == 0)
            {
                return;
            }

            var ids = userIds.Distinct().ToList();
            var existing = await _context.UserInvites
                .Where(i => ids.Contains(i.UserId))
                .ToDictionaryAsync(i => i.UserId);

            foreach (var userId in ids)
            {
                if (!existing.TryGetValue(userId, out var invite))
                {
                    invite = new UserInvite { UserId = userId, IsActive = true };
                    _context.UserInvites.Add(invite);
                }

                invite.Language = language;
                invite.QueuedDate = now;
                invite.NextAttemptDate = now;
                invite.Attempts = 0;
                invite.SentDate = null;
                invite.LastError = null;
            }

            await _context.SaveChangesAsync();
        }

        public async Task<Dictionary<int, UserInvite>> GetForUsersAsync(IReadOnlyCollection<int> userIds)
        {
            var ids = userIds.ToList();
            return await _context.UserInvites
                .AsNoTracking()
                .Where(i => ids.Contains(i.UserId))
                .ToDictionaryAsync(i => i.UserId);
        }
    }
}

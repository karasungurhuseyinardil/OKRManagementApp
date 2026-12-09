using OkrManagement.Core.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;

namespace OkrManagement.DataAccess.Abstract
{
    public interface IUserInviteDal : IEntityRepository<UserInvite>
    {
        /// <summary>Invitations owed and due by <paramref name="now"/>, oldest first, across every company.</summary>
        Task<List<UserInvite>> GetDueAsync(DateTime now, int take);

        /// <summary>When the next owed invitation falls due, or null if none is owed.</summary>
        Task<DateTime?> GetNextDueDateAsync();

        /// <summary>Queues an invitation for each user, or queues an existing one afresh.</summary>
        Task QueueAsync(IReadOnlyCollection<int> userIds, string language, DateTime now);

        Task<Dictionary<int, UserInvite>> GetForUsersAsync(IReadOnlyCollection<int> userIds);
    }
}

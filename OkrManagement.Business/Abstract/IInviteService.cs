using OkrManagement.Core.Utilities.Results;

namespace OkrManagement.Business.Abstract
{
    /// <summary>
    /// Invitation e-mails: queued in the database, sent in the background within
    /// the day's mail allowance, retried when sending fails.
    /// </summary>
    public interface IInviteService
    {
        /// <summary>
        /// Queues an invitation for each user, written in <paramref name="language"/>.
        /// Does not wake the sender: call <see cref="WakeSender"/> once the rows are committed.
        /// </summary>
        Task QueueAsync(IReadOnlyCollection<int> userIds, string language);

        /// <summary>
        /// Has the sender look at the queue now. Only after the transaction that
        /// queued is committed; before, it would see nothing and sleep on.
        /// </summary>
        void WakeSender();

        /// <summary>Invites one user again, in the caller's language. For the admin panel.</summary>
        Task<IResult> ResendAsync(int userId);

        /// <summary>
        /// Sends what is due, a batch at a time. Returns how long the sender may
        /// sleep before anything else falls due.
        /// </summary>
        Task<TimeSpan> SendDueAsync(CancellationToken cancellationToken);
    }
}

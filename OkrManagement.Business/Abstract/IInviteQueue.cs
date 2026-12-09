namespace OkrManagement.Business.Abstract
{
    /// <summary>
    /// Invitations waiting to be mailed. A bulk import of a hundred people must
    /// not hold the request open while a hundred e-mails go out, so it hands the
    /// new users over here and a background worker sends one at a time.
    /// </summary>
    public interface IInviteQueue
    {
        /// <summary>Queues an invitation for each user, written in <paramref name="language"/>.</summary>
        void Enqueue(IEnumerable<int> userIds, string language);

        /// <summary>The next invitation, waiting until there is one.</summary>
        ValueTask<PendingInvite> DequeueAsync(CancellationToken cancellationToken);
    }

    public readonly record struct PendingInvite(int UserId, string Language);
}

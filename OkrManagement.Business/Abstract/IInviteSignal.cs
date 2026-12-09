namespace OkrManagement.Business.Abstract
{
    /// <summary>
    /// Wakes the invitation sender when something was queued, so it need not
    /// wait for its next look at the table. The invitations themselves are in
    /// the database; a lost signal only delays them.
    /// </summary>
    public interface IInviteSignal
    {
        void Notify();

        /// <summary>Returns when notified or when <paramref name="timeout"/> has passed.</summary>
        Task WaitAsync(TimeSpan timeout, CancellationToken cancellationToken);
    }
}

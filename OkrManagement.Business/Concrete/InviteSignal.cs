using OkrManagement.Business.Abstract;

namespace OkrManagement.Business.Concrete
{
    public sealed class InviteSignal : IInviteSignal
    {
        // At most one wake-up is held: ten notifications before the sender looks
        // still mean a single look at the table.
        private readonly SemaphoreSlim _semaphore = new(0, 1);

        public void Notify()
        {
            try
            {
                _semaphore.Release();
            }
            catch (SemaphoreFullException)
            {
                // Already signalled.
            }
        }

        public async Task WaitAsync(TimeSpan timeout, CancellationToken cancellationToken)
        {
            if (timeout <= TimeSpan.Zero)
            {
                return;
            }

            await _semaphore.WaitAsync(timeout, cancellationToken);
        }
    }
}

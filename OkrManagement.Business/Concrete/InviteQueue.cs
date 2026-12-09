using System.Threading.Channels;
using OkrManagement.Business.Abstract;

namespace OkrManagement.Business.Concrete
{
    /// <summary>
    /// In memory: invitations queued when the process stops are lost. A user who
    /// never got one asks for a link with "forgot my password", which reaches
    /// the same screen.
    /// </summary>
    public class InviteQueue : IInviteQueue
    {
        private readonly Channel<PendingInvite> _channel =
            Channel.CreateUnbounded<PendingInvite>(new UnboundedChannelOptions { SingleReader = true });

        public void Enqueue(IEnumerable<int> userIds, string language)
        {
            foreach (var userId in userIds)
            {
                _channel.Writer.TryWrite(new PendingInvite(userId, language));
            }
        }

        public ValueTask<PendingInvite> DequeueAsync(CancellationToken cancellationToken) =>
            _channel.Reader.ReadAsync(cancellationToken);
    }
}

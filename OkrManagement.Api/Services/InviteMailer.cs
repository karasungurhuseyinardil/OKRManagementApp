using OkrManagement.Business.Abstract;
using OkrManagement.Core.Localization;
using OkrManagement.DataAccess.Abstract;

namespace OkrManagement.Api.Services
{
    /// <summary>Sends the invitations a bulk import queued, one after another.</summary>
    public class InviteMailer : BackgroundService
    {
        // Spaced out so a large import does not hit the mail provider's rate limit.
        private static readonly TimeSpan Gap = TimeSpan.FromMilliseconds(250);

        private readonly IInviteQueue _queue;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<InviteMailer> _logger;

        public InviteMailer(IInviteQueue queue, IServiceScopeFactory scopeFactory, ILogger<InviteMailer> logger)
        {
            _queue = queue;
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                PendingInvite invite;
                try
                {
                    invite = await _queue.DequeueAsync(stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    return;
                }

                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    scope.ServiceProvider.GetRequiredService<ILanguageContext>().Use(invite.Language);

                    var user = await scope.ServiceProvider.GetRequiredService<IUserDal>()
                        .GetAsync(u => u.Id == invite.UserId);

                    if (user is { IsActive: true })
                    {
                        await scope.ServiceProvider.GetRequiredService<IPasswordResetService>().SendInviteAsync(user);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Sending the queued invitation to user {UserId} failed.", invite.UserId);
                }

                try
                {
                    await Task.Delay(Gap, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }
    }
}

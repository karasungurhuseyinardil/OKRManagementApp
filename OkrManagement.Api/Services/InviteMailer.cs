using OkrManagement.Business.Abstract;

namespace OkrManagement.Api.Services
{
    /// <summary>
    /// Sends the invitations waiting in the database. Woken when one is queued,
    /// and in any case every few minutes; after a restart it picks up where it
    /// left off, since nothing it owes is held in memory.
    /// </summary>
    public class InviteMailer : BackgroundService
    {
        private static readonly TimeSpan AfterError = TimeSpan.FromMinutes(1);

        private readonly IInviteSignal _signal;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly DatabaseInitializer _database;
        private readonly ILogger<InviteMailer> _logger;

        public InviteMailer(IInviteSignal signal, IServiceScopeFactory scopeFactory, DatabaseInitializer database,
            ILogger<InviteMailer> logger)
        {
            _database = database;
            _signal = signal;
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await _database.WaitUntilReadyAsync(stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                TimeSpan sleep;
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    sleep = await scope.ServiceProvider.GetRequiredService<IInviteService>().SendDueAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    // The database may be briefly unreachable.
                    _logger.LogError(ex, "Sending queued invitations failed; trying again shortly.");
                    sleep = AfterError;
                }

                try
                {
                    await _signal.WaitAsync(sleep, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }
    }
}

using OkrManagement.Business.Abstract;

namespace OkrManagement.Api.Services
{
    /// <summary>
    /// Files "due soon" notifications once a day. The work itself lives in
    /// INotificationService and is idempotent, so a missed or repeated run is
    /// harmless - this class only decides when.
    /// </summary>
    public class DueKeyResultNotifier : BackgroundService
    {
        private static readonly TimeSpan Interval = TimeSpan.FromDays(1);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly DatabaseInitializer _database;
        private readonly ILogger<DueKeyResultNotifier> _logger;

        public DueKeyResultNotifier(IServiceScopeFactory scopeFactory, DatabaseInitializer database,
            ILogger<DueKeyResultNotifier> logger)
        {
            _database = database;
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // A first run against a missing database would cost a whole day.
            await _database.WaitUntilReadyAsync(stoppingToken);

            using var timer = new PeriodicTimer(Interval);

            do
            {
                try
                {
                    // The service is scoped; a long-lived singleton cannot hold it.
                    using var scope = _scopeFactory.CreateScope();
                    var notifications = scope.ServiceProvider.GetRequiredService<INotificationService>();

                    await notifications.GenerateDueSoonNotificationsAsync();
                }
                catch (Exception ex)
                {
                    // A bad run must not take the loop down with it.
                    _logger.LogError(ex, "Scanning for key results nearing their target date failed.");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
    }
}

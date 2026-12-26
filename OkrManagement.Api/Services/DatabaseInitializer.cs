using Microsoft.EntityFrameworkCore;
using OkrManagement.Business.Abstract;
using OkrManagement.DataAccess.Concrete.Context;
using OkrManagement.DataAccess.Seed;

namespace OkrManagement.Api.Services
{
    public enum DatabaseState
    {
        /// <summary>The first attempt has not finished yet.</summary>
        Starting,

        /// <summary>Migrated and seeded; requests can be served.</summary>
        Ready,

        /// <summary>Could not connect. Not this build's fault, so it keeps trying.</summary>
        Unreachable,

        /// <summary>Connected, but a migration or the seed failed.</summary>
        Failed
    }

    /// <summary>
    /// Migrates and seeds the database, and keeps trying until it has. A host that
    /// starts while its database is down opens its port anyway, says so, and
    /// recovers by itself once the database answers.
    /// </summary>
    public sealed class DatabaseInitializer
    {
        private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(15);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<DatabaseInitializer> _logger;
        private readonly TaskCompletionSource _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private volatile DatabaseState _state = DatabaseState.Starting;

        public DatabaseInitializer(IServiceScopeFactory scopeFactory, IConfiguration configuration,
            ILogger<DatabaseInitializer> logger)
        {
            _scopeFactory = scopeFactory;
            _configuration = configuration;
            _logger = logger;
        }

        public DatabaseState State => _state;

        /// <summary>For background work that has nothing to do before the database is there.</summary>
        public Task WaitUntilReadyAsync(CancellationToken cancellationToken) => _ready.Task.WaitAsync(cancellationToken);

        /// <summary>Ends when the database is ready or the host stops.</summary>
        public async Task RunAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    await PrepareAsync(cancellationToken);

                    _state = DatabaseState.Ready;
                    _ready.TrySetResult();
                    return;
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    _state = await CanConnectAsync(cancellationToken) ? DatabaseState.Failed : DatabaseState.Unreachable;
                    _logger.LogError(ex, "Preparing the database failed ({State}); trying again in {Seconds} seconds.",
                        _state, RetryDelay.TotalSeconds);
                }

                try
                {
                    await Task.Delay(RetryDelay, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }

        public async Task<bool> CanConnectAsync(CancellationToken cancellationToken)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                return await scope.ServiceProvider.GetRequiredService<OkrManagementContext>()
                    .Database.CanConnectAsync(cancellationToken);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private async Task PrepareAsync(CancellationToken cancellationToken)
        {
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<OkrManagementContext>();

            await context.Database.MigrateAsync(cancellationToken);
            await DatabaseSeeder.SeedAsync(context, password: _configuration["Seed:Password"]);

            // Four fictional demo companies with their people and OKRs, for trying the
            // app out. Off unless Seed:DemoData is true; adds only what is not there yet.
            if (_configuration.GetValue<bool>("Seed:DemoData"))
            {
                try
                {
                    var added = await DemoDataSeeder.SeedAsync(context, _configuration["Seed:DemoPassword"]);
                    if (added.Count > 0)
                    {
                        _logger.LogInformation("Added demo companies: {Companies}.", string.Join(", ", added));
                    }

                    var measured = await DemoDataSeeder.MeasureExistingAsync(context);
                    if (measured > 0)
                    {
                        _logger.LogInformation("Gave {Count} demo key results their measured values.", measured);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Adding the demo companies failed. Nothing of the company that failed was kept.");
                }
            }

            // Progress typed in by hand - seed data, rows older than the rollup - can
            // disagree with the key results it is shown as derived from. Every write keeps
            // it right from then on; this settles what was already there.
            try
            {
                var corrected = await scope.ServiceProvider
                    .GetRequiredService<IProgressRollupService>()
                    .RecalculateAllAsync();

                if (corrected > 0)
                {
                    _logger.LogInformation("Recalculated progress on {Count} objectives that disagreed with what they are derived from.", corrected);
                }
            }
            catch (Exception ex)
            {
                // The figures stay as they were; the next write to each corrects it.
                _logger.LogError(ex, "Recalculating progress on startup failed.");
            }
        }
    }
}

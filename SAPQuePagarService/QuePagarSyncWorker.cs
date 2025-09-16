using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SAPQuePagarDataAccess;
using SAPQuePagarModels;

namespace SAPQuePagarService
{
    /// <summary>
    /// Background service that handles the automated synchronization with QuePagar
    /// </summary>
    public class QuePagarSyncWorker : BackgroundService
    {
        private readonly ILogger<QuePagarSyncWorker> _logger;
        private readonly IServiceProvider _serviceProvider;
        private readonly IConfiguration _configuration;
        private readonly IntegrationConfig _integrationConfig;

        public QuePagarSyncWorker(
            ILogger<QuePagarSyncWorker> logger,
            IServiceProvider serviceProvider,
            IConfiguration configuration)
        {
            _logger = logger;
            _serviceProvider = serviceProvider;
            _configuration = configuration;
            _integrationConfig = _configuration.GetSection("IntegrationConfig").Get<IntegrationConfig>() ?? new IntegrationConfig();
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("QuePagar Sync Worker started at: {Time}", DateTimeOffset.Now);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await PerformSyncAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred during sync operation");
                }

                var interval = TimeSpan.FromMinutes(_integrationConfig.SyncIntervalMinutes);
                _logger.LogInformation("Next sync scheduled in {Interval} minutes", interval.TotalMinutes);
                
                await Task.Delay(interval, stoppingToken);
            }

            _logger.LogInformation("QuePagar Sync Worker stopped at: {Time}", DateTimeOffset.Now);
        }

        private async Task PerformSyncAsync()
        {
            using var scope = _serviceProvider.CreateScope();
            var integrationService = scope.ServiceProvider.GetRequiredService<IntegrationService>();

            try
            {
                _logger.LogInformation("Starting sync operation at {Time}", DateTimeOffset.Now);

                var result = await integrationService.SyncDocumentsAsync();

                if (result.Success)
                {
                    _logger.LogInformation("Sync completed successfully. Processed {Count} documents", result.ProcessedCount);
                }
                else
                {
                    _logger.LogError("Sync failed: {Message}", result.Message);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception during sync operation");
            }
        }

        public override async Task StartAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("QuePagar Sync Worker is starting...");
            await base.StartAsync(cancellationToken);
        }

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("QuePagar Sync Worker is stopping...");
            await base.StopAsync(cancellationToken);
        }
    }
}

using AceJobAgencyApp.Services;

namespace AceJobAgencyApp.BackgroundServices
{
    /// <summary>
    /// Background service that periodically cleans up expired sessions
    /// </summary>
    public class SessionCleanupService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<SessionCleanupService> _logger;
        private readonly TimeSpan _cleanupInterval = TimeSpan.FromMinutes(5);

        public SessionCleanupService(
            IServiceProvider serviceProvider,
            ILogger<SessionCleanupService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Session Cleanup Service started");

            // Wait for the application to fully start before beginning cleanup
            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await CleanupExpiredSessionsAsync();
                    await Task.Delay(_cleanupInterval, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    // Graceful shutdown, don't log as error
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error in Session Cleanup Service, will retry");
                    await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
                }
            }

            _logger.LogInformation("Session Cleanup Service stopped");
        }

        private async Task CleanupExpiredSessionsAsync()
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var sessionService = scope.ServiceProvider
                    .GetRequiredService<ISessionManagementService>();

                await sessionService.CleanupExpiredSessionsAsync();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error cleaning up expired sessions");
            }
        }
    }
}

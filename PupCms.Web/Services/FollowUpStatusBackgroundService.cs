namespace PupCms.Web.Services;

public sealed class FollowUpStatusBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<FollowUpStatusBackgroundService> _logger;

    public FollowUpStatusBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<FollowUpStatusBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var followUpService = scope.ServiceProvider.GetRequiredService<IFollowUpService>();
                await followUpService.UpdateElapsedStatusesAsync(stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(exception, "Failed to mark overdue follow-ups as missed.");
            }

            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }
}

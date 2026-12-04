using Microsoft.EntityFrameworkCore;
using PupCms.Web.Data;
using PupCms.Web.Models.Enums;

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
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var now = DateTime.Now;
                await db.FollowUps
                    .Where(followUp => followUp.Status == FollowUpStatus.Scheduled
                        && followUp.ScheduledDate < now)
                    .ExecuteUpdateAsync(
                        updates => updates.SetProperty(followUp => followUp.Status, FollowUpStatus.Missed),
                        stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(exception, "Failed to mark overdue follow-ups as missed.");
            }

            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }
}

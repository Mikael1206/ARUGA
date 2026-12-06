using Microsoft.EntityFrameworkCore;
using PupCms.Web.Data;
using PupCms.Web.Models.Enums;

namespace PupCms.Web.Services;

public static class FollowUpStatusUpdater
{
    private static readonly TimeSpan GracePeriod = TimeSpan.FromHours(1);

    public static async Task UpdateAsync(
        ApplicationDbContext db,
        DateTime now,
        CancellationToken cancellationToken = default)
    {
        var gracePeriodStart = now - GracePeriod;

        var enteringGracePeriod = await db.FollowUps
            .Where(followUp => followUp.Status == FollowUpStatus.Scheduled
                && followUp.Outcome == FollowUpOutcome.NotSet
                && followUp.ScheduledDate <= now
                && followUp.ScheduledDate > gracePeriodStart)
            .ToListAsync(cancellationToken);

        foreach (var followUp in enteringGracePeriod)
        {
            followUp.Status = FollowUpStatus.Ongoing;
        }
        if (enteringGracePeriod.Count > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        var gracePeriodExpired = await db.FollowUps
            .Where(followUp => (followUp.Status == FollowUpStatus.Scheduled
                    || followUp.Status == FollowUpStatus.Ongoing)
                && followUp.Outcome == FollowUpOutcome.NotSet
                && followUp.ScheduledDate <= gracePeriodStart)
            .ToListAsync(cancellationToken);

        foreach (var followUp in gracePeriodExpired)
        {
            followUp.Status = FollowUpStatus.Missed;
        }
        if (gracePeriodExpired.Count > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}

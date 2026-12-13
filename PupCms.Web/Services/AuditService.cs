using Microsoft.EntityFrameworkCore;
using PupCms.Web.Data;
using PupCms.Web.Models;
using PupCms.Web.ViewModels;

namespace PupCms.Web.Services;

public sealed class AuditService : IAuditService
{
    private readonly ApplicationDbContext _db;

    public AuditService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task LogAsync(string userId, string action, string entityName, string entityId)
    {
        _db.AuditLogs.Add(new AuditLog
        {
            UserId = userId,
            Action = action,
            EntityName = entityName,
            EntityId = entityId,
            Timestamp = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<AuditLogItemViewModel>> GetAsync(
        string? userId,
        DateTime? from,
        DateTime? to)
    {
        IQueryable<AuditLog> query = _db.AuditLogs
            .AsNoTracking()
            .Include(audit => audit.User);

        if (!string.IsNullOrWhiteSpace(userId))
        {
            query = query.Where(audit => audit.UserId == userId);
        }

        if (from.HasValue)
        {
            var fromDate = DateTime.SpecifyKind(from.Value.Date, DateTimeKind.Local).ToUniversalTime();
            query = query.Where(audit => audit.Timestamp >= fromDate);
        }

        if (to.HasValue)
        {
            var toExclusive = DateTime.SpecifyKind(to.Value.Date.AddDays(1), DateTimeKind.Local).ToUniversalTime();
            query = query.Where(audit => audit.Timestamp < toExclusive);
        }

        return await query
            .OrderByDescending(audit => audit.Timestamp)
            .Select(audit => new AuditLogItemViewModel
            {
                AuditLogId = audit.AuditLogId,
                UserId = audit.UserId,
                UserName = audit.User.FullName,
                Action = audit.Action,
                EntityName = audit.EntityName,
                EntityId = audit.EntityId,
                Timestamp = audit.Timestamp
            })
            .ToListAsync();
    }

    public async Task<IReadOnlyList<AuditUserFilterViewModel>> GetUsersAsync()
    {
        return await _db.AuditLogs
            .AsNoTracking()
            .Include(audit => audit.User)
            .Select(audit => new { audit.UserId, audit.User.FullName })
            .Distinct()
            .OrderBy(audit => audit.FullName)
            .Select(audit => new AuditUserFilterViewModel
            {
                UserId = audit.UserId,
                UserName = audit.FullName
            })
            .ToListAsync();
    }
}

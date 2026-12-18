using Microsoft.EntityFrameworkCore;
using PupCms.Web.Data;
using PupCms.Web.Models;
using PupCms.Web.Models.Enums;
using PupCms.Web.ViewModels;

namespace PupCms.Web.Services;

public sealed class DashboardService : IDashboardService
{
    private readonly ApplicationDbContext _db;

    public DashboardService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<DashboardViewModel> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.Now;
        await FollowUpStatusUpdater.UpdateAsync(_db, now, cancellationToken);

        var today = now.Date;
        var tomorrow = today.AddDays(1);
        var nextWeekEnd = today.AddDays(8);
        var activeFollowUps = _db.FollowUps.AsNoTracking()
            .Where(followUp => followUp.Status == FollowUpStatus.Scheduled
                || followUp.Status == FollowUpStatus.Ongoing);

        var dueToday = await activeFollowUps
            .Where(followUp => followUp.ScheduledDate >= today && followUp.ScheduledDate < tomorrow)
            .CountAsync(cancellationToken);
        var nextSevenDays = await activeFollowUps
            .Where(followUp => followUp.ScheduledDate >= tomorrow && followUp.ScheduledDate < nextWeekEnd)
            .CountAsync(cancellationToken);
        var overdue = await _db.FollowUps
            .AsNoTracking()
            .CountAsync(followUp => followUp.Status == FollowUpStatus.Missed, cancellationToken);
        var lowStock = await _db.Medicines
            .AsNoTracking()
            .CountAsync(medicine => medicine.StockQuantity <= medicine.ReorderLevel, cancellationToken);
        var pendingApprovalUsers = await (
            from user in _db.Users.AsNoTracking()
            join userRole in _db.UserRoles on user.Id equals userRole.UserId
            join role in _db.Roles on userRole.RoleId equals role.Id
            where !user.IsApproved
                && (role.Name == AppRoles.Student || role.Name == AppRoles.Professor)
            select user
        ).Distinct().ToListAsync(cancellationToken);
        var pendingApprovals = pendingApprovalUsers.Count(user =>
            !user.LockoutEnd.HasValue || user.LockoutEnd.Value <= DateTimeOffset.UtcNow);

        var dueTodayItems = await GetFollowUpItems(activeFollowUps
                .Where(followUp => followUp.ScheduledDate >= today && followUp.ScheduledDate < tomorrow))
            .Take(5)
            .ToListAsync(cancellationToken);
        var upcomingItems = await GetFollowUpItems(activeFollowUps
                .Where(followUp => followUp.ScheduledDate >= tomorrow && followUp.ScheduledDate < nextWeekEnd))
            .Take(8)
            .ToListAsync(cancellationToken);
        var lowStockItems = await _db.Medicines
            .AsNoTracking()
            .Where(medicine => medicine.StockQuantity <= medicine.ReorderLevel)
            .OrderBy(medicine => medicine.StockQuantity)
            .ThenBy(medicine => medicine.Name)
            .Select(medicine => new DashboardMedicineItemViewModel
            {
                Name = medicine.Name,
                StockQuantity = medicine.StockQuantity,
                Unit = medicine.Unit,
                ReorderLevel = medicine.ReorderLevel
            })
            .Take(5)
            .ToListAsync(cancellationToken);

        return new DashboardViewModel
        {
            Today = today,
            DueTodayCount = dueToday,
            NextSevenDaysCount = nextSevenDays,
            OverdueCount = overdue,
            LowStockCount = lowStock,
            PendingApprovalsCount = pendingApprovals,
            UpcomingFollowUps = upcomingItems,
            DueTodayFollowUps = dueTodayItems,
            LowStockMedicines = lowStockItems
        };
    }

    private static IQueryable<DashboardFollowUpItemViewModel> GetFollowUpItems(IQueryable<FollowUp> query) =>
        query.OrderBy(followUp => followUp.ScheduledDate)
            .Select(followUp => new DashboardFollowUpItemViewModel
            {
                FollowUpId = followUp.FollowUpId,
                VisitId = followUp.VisitId,
                PatientName = followUp.Patient.MiddleName == null || followUp.Patient.MiddleName == ""
                    ? followUp.Patient.FirstName + " " + followUp.Patient.LastName
                    : followUp.Patient.FirstName + " " + followUp.Patient.MiddleName + " " + followUp.Patient.LastName,
                Reason = followUp.Reason,
                ScheduledDate = followUp.ScheduledDate,
                AssignedClinicianName = followUp.AssignedClinician.FullName,
                Status = followUp.Status.ToString()
            });
}

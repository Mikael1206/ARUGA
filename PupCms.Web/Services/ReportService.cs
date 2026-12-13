using Microsoft.EntityFrameworkCore;
using PupCms.Web.Data;
using PupCms.Web.Models.Enums;
using PupCms.Web.ViewModels;

namespace PupCms.Web.Services;

public sealed class ReportService : IReportService
{
    private readonly ApplicationDbContext _db;
    private readonly IFollowUpService _followUpService;

    public ReportService(ApplicationDbContext db, IFollowUpService followUpService)
    {
        _db = db;
        _followUpService = followUpService;
    }

    public async Task<FollowUpCompletionRateViewModel> GetCompletionRateAsync(
        ReportFilterViewModel filter,
        CancellationToken cancellationToken = default)
    {
        var start = filter.StartDate;
        var endExclusive = filter.EndDateExclusive;

        var followUps = await _db.FollowUps
            .AsNoTracking()
            .Where(followUp => followUp.ScheduledDate >= start
                && followUp.ScheduledDate < endExclusive
                && followUp.Status != FollowUpStatus.Cancelled)
            .Select(followUp => followUp.Status)
            .ToListAsync(cancellationToken);

        var statusCounts = Enum.GetValues<FollowUpStatus>()
            .Where(status => status != FollowUpStatus.Cancelled)
            .Select(status => new FollowUpStatusCountViewModel
            {
                Status = status.ToString(),
                Count = followUps.Count(value => value == status)
            })
            .ToList();

        var eligibleCount = followUps.Count;
        var completedCount = followUps.Count(status => status == FollowUpStatus.Completed);
        var percentage = eligibleCount == 0
            ? 0m
            : Math.Round((decimal)completedCount * 100m / eligibleCount, 2);

        return new FollowUpCompletionRateViewModel
        {
            Filter = filter,
            StatusCounts = statusCounts,
            EligibleCount = eligibleCount,
            CompletedCount = completedCount,
            CompletionPercentage = percentage
        };
    }

    public async Task<MissedFollowUpReportViewModel> GetMissedFollowUpsAsync(
        ReportFilterViewModel filter,
        CancellationToken cancellationToken = default)
    {
        await _followUpService.UpdateElapsedStatusesAsync(cancellationToken);

        var start = filter.StartDate;
        var endExclusive = filter.EndDateExclusive;

        var items = await _db.FollowUps
            .AsNoTracking()
            .Where(followUp => followUp.Status == FollowUpStatus.Missed
                && followUp.ScheduledDate >= start
                && followUp.ScheduledDate < endExclusive)
            .OrderBy(followUp => followUp.ScheduledDate)
            .Select(followUp => new MissedFollowUpReportItemViewModel
            {
                PatientName = followUp.Patient.MiddleName == null || followUp.Patient.MiddleName == ""
                    ? followUp.Patient.FirstName + " " + followUp.Patient.LastName
                    : followUp.Patient.FirstName + " " + followUp.Patient.MiddleName + " " + followUp.Patient.LastName,
                IdNumber = followUp.Patient.IdNumber,
                ScheduledDate = followUp.ScheduledDate,
                Reason = followUp.Reason,
                AssignedClinicianName = followUp.AssignedClinician.FullName
            })
            .ToListAsync(cancellationToken);

        return new MissedFollowUpReportViewModel
        {
            Filter = filter,
            Items = items
        };
    }

    public async Task<VisitsPerCollegeReportViewModel> GetVisitsPerCollegeAsync(
        ReportFilterViewModel filter,
        CancellationToken cancellationToken = default)
    {
        var start = filter.StartDate;
        var endExclusive = filter.EndDateExclusive;

        var items = await _db.Visits
            .AsNoTracking()
            .Where(visit => visit.VisitDate >= start && visit.VisitDate < endExclusive)
            .GroupBy(visit => visit.Patient.College)
            .Select(group => new CollegeVisitCountViewModel
            {
                College = group.Key,
                VisitCount = group.Count()
            })
            .OrderByDescending(item => item.VisitCount)
            .ThenBy(item => item.College)
            .ToListAsync(cancellationToken);

        return new VisitsPerCollegeReportViewModel
        {
            Filter = filter,
            Items = items
        };
    }

    public async Task<TopComplaintsReportViewModel> GetTopComplaintsAsync(
        ReportFilterViewModel filter,
        CancellationToken cancellationToken = default)
    {
        var start = filter.StartDate;
        var endExclusive = filter.EndDateExclusive;

        var complaints = await _db.Visits
            .AsNoTracking()
            .Where(visit => visit.VisitDate >= start && visit.VisitDate < endExclusive)
            .Select(visit => visit.Complaint)
            .ToListAsync(cancellationToken);

        var items = complaints
            .Where(complaint => !string.IsNullOrWhiteSpace(complaint))
            .Select(complaint => complaint.Trim())
            .GroupBy(complaint => complaint, StringComparer.OrdinalIgnoreCase)
            .Select(group => new ComplaintCountViewModel
            {
                Complaint = group.First(),
                Count = group.Count()
            })
            .OrderByDescending(item => item.Count)
            .ThenBy(item => item.Complaint, StringComparer.OrdinalIgnoreCase)
            .Take(10)
            .ToList();

        return new TopComplaintsReportViewModel
        {
            Filter = filter,
            Items = items
        };
    }
}

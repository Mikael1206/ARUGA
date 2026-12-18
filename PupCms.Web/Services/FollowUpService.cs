using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PupCms.Web.Data;
using PupCms.Web.Models;
using PupCms.Web.Models.Enums;
using PupCms.Web.ViewModels;

namespace PupCms.Web.Services;

public sealed class FollowUpService : IFollowUpService
{
    private const string InvalidVisitMessage = "The selected visit could not be found.";
    private const string InvalidClinicianMessage = "Choose an approved clinic staff member.";

    private readonly ApplicationDbContext _db;

    public FollowUpService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<FollowUpCreateViewModel?> GetCreateModelAsync(int visitId)
    {
        var visit = await _db.Visits
            .AsNoTracking()
            .Where(candidate => candidate.VisitId == visitId)
            .Select(candidate => new
            {
                candidate.VisitId,
                candidate.PatientId,
                PatientName = candidate.Patient.MiddleName == null || candidate.Patient.MiddleName == ""
                    ? candidate.Patient.FirstName + " " + candidate.Patient.LastName
                    : candidate.Patient.FirstName + " " + candidate.Patient.MiddleName + " " + candidate.Patient.LastName,
                candidate.VisitDate,
                candidate.Complaint
            })
            .SingleOrDefaultAsync();

        if (visit is null)
        {
            return null;
        }

        var model = new FollowUpCreateViewModel
        {
            VisitId = visit.VisitId,
            PatientId = visit.PatientId,
            PatientName = visit.PatientName,
            VisitDate = visit.VisitDate,
            Complaint = visit.Complaint,
            ScheduledDate = DateTime.Today.AddDays(1)
        };
        await PopulateCliniciansAsync(model);
        return model;
    }

    public async Task<FollowUpListViewModel> GetAllAsync(
        string? searchText = null,
        string? filter = null,
        CancellationToken cancellationToken = default)
    {
        await UpdateElapsedStatusesAsync(cancellationToken);

        var query = _db.FollowUps.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(searchText))
        {
            var terms = searchText.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var term in terms)
            {
                query = query.Where(followUp =>
                    followUp.Patient.FirstName.Contains(term)
                    || followUp.Patient.LastName.Contains(term)
                    || (followUp.Patient.MiddleName != null && followUp.Patient.MiddleName.Contains(term))
                    || followUp.Patient.IdNumber.Contains(term));
            }
        }

        var today = DateTime.Today;
        if (filter == "due-today")
        {
            query = query.Where(followUp =>
                (followUp.Status == FollowUpStatus.Scheduled || followUp.Status == FollowUpStatus.Ongoing)
                && followUp.ScheduledDate >= today && followUp.ScheduledDate < today.AddDays(1));
        }
        else if (filter == "next-seven-days")
        {
            query = query.Where(followUp =>
                (followUp.Status == FollowUpStatus.Scheduled || followUp.Status == FollowUpStatus.Ongoing)
                && followUp.ScheduledDate >= today.AddDays(1) && followUp.ScheduledDate < today.AddDays(8));
        }
        else if (!string.IsNullOrWhiteSpace(filter) && filter != "all")
        {
            query = query.Where(followUp => followUp.Status.ToString() == filter);
        }

        var followUps = await query
            .OrderByDescending(followUp => followUp.CreatedAt)
            .ThenByDescending(followUp => followUp.FollowUpId)
            .Select(followUp => new FollowUpListItemViewModel
            {
                FollowUpId = followUp.FollowUpId,
                VisitId = followUp.VisitId,
                PatientName = followUp.Patient.MiddleName == null || followUp.Patient.MiddleName == ""
                    ? followUp.Patient.FirstName + " " + followUp.Patient.LastName
                    : followUp.Patient.FirstName + " " + followUp.Patient.MiddleName + " " + followUp.Patient.LastName,
                PatientIdNumber = followUp.Patient.IdNumber,
                Reason = followUp.Reason,
                ScheduledDate = followUp.ScheduledDate,
                AssignedClinicianName = followUp.AssignedClinician.FullName,
                Status = followUp.Status.ToString()
            })
            .ToListAsync(cancellationToken);

        return new FollowUpListViewModel
        {
            FollowUps = followUps,
            SearchText = searchText,
            SelectedFilter = filter ?? "all"
        };
    }

    public async Task<IReadOnlyList<StudentFollowUpListItemViewModel>> GetStudentFollowUpsAsync(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Array.Empty<StudentFollowUpListItemViewModel>();
        }

        return await _db.FollowUps
            .AsNoTracking()
            .Where(followUp => followUp.Patient.UserId == userId)
            .OrderBy(followUp => followUp.ScheduledDate)
            .Select(followUp => new StudentFollowUpListItemViewModel
            {
                FollowUpId = followUp.FollowUpId,
                ScheduledDate = followUp.ScheduledDate,
                Status = followUp.Status.ToString(),
                Reason = followUp.Reason,
                Instructions = followUp.Instructions
            })
            .ToListAsync();
    }

    public async Task<StudentFollowUpDetailsViewModel?> GetStudentFollowUpDetailsAsync(int followUpId, string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return null;
        }

        return await _db.FollowUps
            .AsNoTracking()
            .Where(followUp => followUp.FollowUpId == followUpId
                && followUp.Patient.UserId == userId)
            .Select(followUp => new StudentFollowUpDetailsViewModel
            {
                FollowUpId = followUp.FollowUpId,
                ScheduledDate = followUp.ScheduledDate,
                Status = followUp.Status.ToString(),
                Reason = followUp.Reason,
                Instructions = followUp.Instructions
            })
            .SingleOrDefaultAsync();
    }

    public Task UpdateElapsedStatusesAsync(CancellationToken cancellationToken = default)
    {
        return FollowUpStatusUpdater.UpdateAsync(_db, DateTime.Now, cancellationToken);
    }

    public async Task<FollowUpOperationResult> CreateAsync(FollowUpCreateViewModel model)
    {
        if (model.ScheduledDate is null || model.ScheduledDate.Value < DateTime.Now)
        {
            return new FollowUpOperationResult(false, "Choose a date that is today or later.");
        }

        var visit = await _db.Visits
            .AsNoTracking()
            .Where(candidate => candidate.VisitId == model.VisitId)
            .Select(candidate => new { candidate.VisitId, candidate.PatientId })
            .SingleOrDefaultAsync();
        if (visit is null || visit.PatientId != model.PatientId)
        {
            return new FollowUpOperationResult(false, InvalidVisitMessage);
        }

        var clinicianIsApprovedStaff = await (
            from user in _db.Users
            join userRole in _db.UserRoles on user.Id equals userRole.UserId
            join role in _db.Roles on userRole.RoleId equals role.Id
            where user.Id == model.AssignedClinicianId
                  && user.IsApproved
                  && role.Name == AppRoles.Admin
            select user.Id
        ).AnyAsync();
        if (!clinicianIsApprovedStaff)
        {
            return new FollowUpOperationResult(false, InvalidClinicianMessage);
        }

        var followUpToCreate = new FollowUp
        {
            VisitId = visit.VisitId,
            PatientId = visit.PatientId,
            AssignedClinicianId = model.AssignedClinicianId,
            ScheduledDate = model.ScheduledDate.Value,
            Reason = model.Reason.Trim(),
            Instructions = model.Instructions.Trim(),
            Status = FollowUpStatus.Scheduled,
            Outcome = FollowUpOutcome.NotSet,
            CreatedAt = DateTime.UtcNow
        };
        _db.FollowUps.Add(followUpToCreate);

        await _db.SaveChangesAsync();
        return new FollowUpOperationResult(true, FollowUpId: followUpToCreate.FollowUpId);
    }

    public async Task<FollowUpOperationResult> UpdateStatusAsync(
        int followUpId,
        FollowUpStatus status,
        FollowUpOutcome outcome,
        string? outcomeNotes,
        string? cancellationReason,
        DateTime? nextScheduledDate)
    {
        await UpdateElapsedStatusesAsync();

        if (!Enum.IsDefined(status) || !Enum.IsDefined(outcome)
            || status is not (FollowUpStatus.Completed or FollowUpStatus.Missed or FollowUpStatus.Cancelled))
        {
            return new FollowUpOperationResult(false, "Choose Missed, Completed, or Cancelled.");
        }
        if (status == FollowUpStatus.Completed && outcome == FollowUpOutcome.NotSet)
        {
            return new FollowUpOperationResult(false, "Choose an outcome when completing a follow-up.");
        }
        if (status == FollowUpStatus.Cancelled && string.IsNullOrWhiteSpace(cancellationReason))
        {
            return new FollowUpOperationResult(false, "Enter a reason for cancelling the follow-up.");
        }
        if (status == FollowUpStatus.Cancelled && cancellationReason!.Trim().Length > 1000)
        {
            return new FollowUpOperationResult(false, "Cancellation reason must be 1000 characters or fewer.");
        }
        if (outcomeNotes?.Length > 2000)
        {
            return new FollowUpOperationResult(false, "Outcome notes must be 2000 characters or fewer.");
        }
        if (status == FollowUpStatus.Completed
            && outcome == FollowUpOutcome.NeedsAnotherFollowUp
            && (nextScheduledDate is null || nextScheduledDate.Value < DateTime.Now))
        {
            return new FollowUpOperationResult(false, "Choose a date and time today or later for the next follow-up.");
        }

        var followUp = await _db.FollowUps.SingleOrDefaultAsync(candidate => candidate.FollowUpId == followUpId);
        if (followUp is null)
        {
            return new FollowUpOperationResult(false, "The follow-up could not be found.");
        }

        if (status == FollowUpStatus.Missed)
        {
            if (followUp.Status != FollowUpStatus.Ongoing)
            {
                return new FollowUpOperationResult(false, "Only ongoing follow-ups can be marked missed during the grace period.");
            }
        }
        else if (followUp.Status is not (FollowUpStatus.Scheduled or FollowUpStatus.Ongoing))
        {
            return new FollowUpOperationResult(false, "Only scheduled or ongoing follow-ups can be updated.");
        }

        followUp.Status = status;
        followUp.CompletedAt = status == FollowUpStatus.Completed ? DateTime.UtcNow : null;
        followUp.Outcome = status == FollowUpStatus.Completed ? outcome : FollowUpOutcome.NotSet;
        followUp.OutcomeNotes = status == FollowUpStatus.Completed
            ? (string.IsNullOrWhiteSpace(outcomeNotes) ? null : outcomeNotes.Trim())
            : null;
        followUp.CancellationReason = status == FollowUpStatus.Cancelled ? cancellationReason!.Trim() : null;

        if (status == FollowUpStatus.Completed
            && outcome == FollowUpOutcome.NeedsAnotherFollowUp)
        {
            _db.FollowUps.Add(new FollowUp
            {
                VisitId = followUp.VisitId,
                PatientId = followUp.PatientId,
                AssignedClinicianId = followUp.AssignedClinicianId,
                ScheduledDate = nextScheduledDate!.Value,
                Reason = followUp.Reason,
                Instructions = followUp.Instructions,
                Status = FollowUpStatus.Scheduled,
                Outcome = FollowUpOutcome.NotSet,
                PreviousFollowUpId = followUp.FollowUpId,
                CreatedAt = DateTime.UtcNow
            });
        }

        await _db.SaveChangesAsync();
        return new FollowUpOperationResult(true, FollowUpId: followUp.FollowUpId);
    }

    public async Task<FollowUpOperationResult> RescheduleAsync(int followUpId, DateTime scheduledDate)
    {
        if (scheduledDate < DateTime.Now)
        {
            return new FollowUpOperationResult(false, "Choose a date and time in the future.");
        }

        var followUp = await _db.FollowUps.SingleOrDefaultAsync(candidate => candidate.FollowUpId == followUpId);
        if (followUp is null)
        {
            return new FollowUpOperationResult(false, "The follow-up could not be found.");
        }
        await UpdateElapsedStatusesAsync();
        if (followUp.Status is not (FollowUpStatus.Scheduled or FollowUpStatus.Ongoing or FollowUpStatus.Missed))
        {
            return new FollowUpOperationResult(false, "Only scheduled, ongoing, or missed follow-ups can be rescheduled.");
        }

        followUp.Status = FollowUpStatus.Rescheduled;
        var rescheduledFollowUp = new FollowUp
        {
            VisitId = followUp.VisitId,
            PatientId = followUp.PatientId,
            AssignedClinicianId = followUp.AssignedClinicianId,
            ScheduledDate = scheduledDate,
            Reason = followUp.Reason,
            Instructions = followUp.Instructions,
            Status = FollowUpStatus.Scheduled,
            Outcome = FollowUpOutcome.NotSet,
            PreviousFollowUpId = followUp.FollowUpId,
            CreatedAt = DateTime.UtcNow
        };
        _db.FollowUps.Add(rescheduledFollowUp);

        await _db.SaveChangesAsync();
        return new FollowUpOperationResult(true, FollowUpId: rescheduledFollowUp.FollowUpId);
    }

    private async Task PopulateCliniciansAsync(FollowUpCreateViewModel model)
    {
        model.Clinicians = await (
            from user in _db.Users.AsNoTracking()
            join userRole in _db.UserRoles on user.Id equals userRole.UserId
            join role in _db.Roles on userRole.RoleId equals role.Id
            where user.IsApproved && role.Name == AppRoles.Admin
            orderby user.FullName
            select new SelectListItem(user.FullName, user.Id)
        ).Distinct().ToListAsync();
    }
}

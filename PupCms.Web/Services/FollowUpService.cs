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

    public async Task<FollowUpListViewModel> GetAllAsync(string? searchText = null, string? filter = null)
    {
        var query = _db.FollowUps.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(searchText))
        {
            var term = searchText.Trim();
            query = query.Where(followUp =>
                followUp.Patient.FirstName.Contains(term)
                || followUp.Patient.LastName.Contains(term)
                || (followUp.Patient.MiddleName != null && followUp.Patient.MiddleName.Contains(term))
                || followUp.Patient.IdNumber.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(filter) && filter != "all")
        {
            query = query.Where(followUp => followUp.Status.ToString() == filter);
        }

        var followUps = await query
            .OrderBy(followUp => followUp.ScheduledDate)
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
            .ToListAsync();

        return new FollowUpListViewModel
        {
            FollowUps = followUps,
            SearchText = searchText,
            SelectedFilter = filter ?? "all"
        };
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

        _db.FollowUps.Add(new FollowUp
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
        });

        await _db.SaveChangesAsync();
        return new FollowUpOperationResult(true);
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

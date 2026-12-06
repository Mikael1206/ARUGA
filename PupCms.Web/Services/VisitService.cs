using Microsoft.EntityFrameworkCore;
using PupCms.Web.Data;
using PupCms.Web.Models;
using PupCms.Web.Models.Enums;
using PupCms.Web.ViewModels;

namespace PupCms.Web.Services;

public sealed class VisitService : IVisitService
{
    private const string RelatedRecordsDeleteMessage =
        "This visit cannot be deleted because it has follow-ups, dispensed medicine, or other dependent records.";

    private readonly ApplicationDbContext _db;

    public VisitService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<VisitListViewModel?> GetVisitsByPatientAsync(int patientId)
    {
        var patientName = await GetPatientNameAsync(patientId);
        if (patientName is null)
        {
            return null;
        }

        var visits = await _db.Visits
            .AsNoTracking()
            .Where(visit => visit.PatientId == patientId)
            .OrderByDescending(visit => visit.VisitDate)
            .Select(visit => new VisitListItemViewModel
            {
                VisitId = visit.VisitId,
                VisitDate = visit.VisitDate,
                Complaint = visit.Complaint,
                Temperature = visit.Temperature,
                BloodPressure = visit.BloodPressure,
                PulseRate = visit.PulseRate,
                Assessment = visit.Assessment
            })
            .ToListAsync();

        return new VisitListViewModel
        {
            PatientId = patientId,
            PatientName = patientName,
            Visits = visits
        };
    }

    public async Task<VisitDetailsViewModel?> GetVisitByIdAsync(int id)
    {
        var now = DateTime.Now;
        var overdueFollowUps = await _db.FollowUps
            .Where(followUp => followUp.VisitId == id
                && followUp.Status == FollowUpStatus.Scheduled
                && followUp.ScheduledDate < now)
            .ToListAsync();
        foreach (var followUp in overdueFollowUps)
        {
            followUp.Status = FollowUpStatus.Missed;
        }
        if (overdueFollowUps.Count > 0)
        {
            await _db.SaveChangesAsync();
        }

        return await _db.Visits
            .AsNoTracking()
            .Where(visit => visit.VisitId == id)
            .Select(visit => new VisitDetailsViewModel
            {
                VisitId = visit.VisitId,
                PatientId = visit.PatientId,
                PatientName = visit.Patient.MiddleName == null || visit.Patient.MiddleName == ""
                    ? visit.Patient.FirstName + " " + visit.Patient.LastName
                    : visit.Patient.FirstName + " " + visit.Patient.MiddleName + " " + visit.Patient.LastName,
                ClinicianName = visit.Clinician.FullName,
                VisitDate = visit.VisitDate,
                Complaint = visit.Complaint,
                Temperature = visit.Temperature,
                BloodPressure = visit.BloodPressure,
                PulseRate = visit.PulseRate,
                Assessment = visit.Assessment,
                ActionTaken = visit.ActionTaken,
                FollowUps = visit.FollowUps
                    .OrderByDescending(followUp => followUp.ScheduledDate)
                    .Select(followUp => new VisitFollowUpViewModel
                    {
                        FollowUpId = followUp.FollowUpId,
                        ScheduledDate = followUp.ScheduledDate,
                        Reason = followUp.Reason,
                        Status = followUp.Status.ToString(),
                        Outcome = followUp.Outcome.ToString(),
                        OutcomeNotes = followUp.OutcomeNotes,
                        CancellationReason = followUp.CancellationReason,
                        PreviousFollowUpId = followUp.PreviousFollowUpId
                    }).ToList()
            })
            .SingleOrDefaultAsync();
    }

    public Task<VisitEditViewModel?> GetVisitForEditAsync(int id)
    {
        return _db.Visits
            .AsNoTracking()
            .Where(visit => visit.VisitId == id)
            .Select(visit => new VisitEditViewModel
            {
                VisitId = visit.VisitId,
                PatientId = visit.PatientId,
                PatientName = visit.Patient.MiddleName == null || visit.Patient.MiddleName == ""
                    ? visit.Patient.FirstName + " " + visit.Patient.LastName
                    : visit.Patient.FirstName + " " + visit.Patient.MiddleName + " " + visit.Patient.LastName,
                VisitDate = visit.VisitDate,
                Complaint = visit.Complaint,
                Temperature = visit.Temperature,
                BloodPressure = visit.BloodPressure,
                PulseRate = visit.PulseRate,
                Assessment = visit.Assessment,
                ActionTaken = visit.ActionTaken
            })
            .SingleOrDefaultAsync();
    }

    public Task<VisitDeleteViewModel?> GetVisitForDeleteAsync(int id)
    {
        return _db.Visits
            .AsNoTracking()
            .Where(visit => visit.VisitId == id)
            .Select(visit => new VisitDeleteViewModel
            {
                VisitId = visit.VisitId,
                PatientName = visit.Patient.MiddleName == null || visit.Patient.MiddleName == ""
                    ? visit.Patient.FirstName + " " + visit.Patient.LastName
                    : visit.Patient.FirstName + " " + visit.Patient.MiddleName + " " + visit.Patient.LastName,
                VisitDate = visit.VisitDate,
                Complaint = visit.Complaint
            })
            .SingleOrDefaultAsync();
    }

    public Task<string?> GetPatientNameAsync(int patientId)
    {
        return _db.Patients
            .AsNoTracking()
            .Where(patient => patient.PatientId == patientId)
            .Select(patient => patient.MiddleName == null || patient.MiddleName == ""
                ? patient.FirstName + " " + patient.LastName
                : patient.FirstName + " " + patient.MiddleName + " " + patient.LastName)
            .SingleOrDefaultAsync();
    }

    public async Task<VisitOperationResult> CreateAsync(VisitCreateViewModel model, string clinicianId)
    {
        if (!await _db.Patients.AnyAsync(patient => patient.PatientId == model.PatientId))
        {
            return new VisitOperationResult(false, "The selected patient could not be found.");
        }

        if (!await _db.Users.AnyAsync(user => user.Id == clinicianId))
        {
            return new VisitOperationResult(false, "The signed-in clinician could not be found. Please sign in again.");
        }

        var visit = new Visit
        {
            PatientId = model.PatientId,
            ClinicianId = clinicianId,
            VisitDate = model.VisitDate!.Value,
            Complaint = model.Complaint.Trim(),
            Temperature = model.Temperature!.Value,
            BloodPressure = model.BloodPressure.Trim(),
            PulseRate = model.PulseRate!.Value,
            Assessment = model.Assessment.Trim(),
            ActionTaken = model.ActionTaken.Trim()
        };

        _db.Visits.Add(visit);
        await _db.SaveChangesAsync();

        return new VisitOperationResult(true, PatientId: visit.PatientId, VisitId: visit.VisitId);
    }

    public async Task<VisitOperationResult> UpdateAsync(VisitEditViewModel model)
    {
        var visit = await _db.Visits
            .SingleOrDefaultAsync(candidate => candidate.VisitId == model.VisitId);
        if (visit is null)
        {
            return new VisitOperationResult(false, "The visit could not be found.");
        }

        visit.VisitDate = model.VisitDate!.Value;
        visit.Complaint = model.Complaint.Trim();
        visit.Temperature = model.Temperature!.Value;
        visit.BloodPressure = model.BloodPressure.Trim();
        visit.PulseRate = model.PulseRate!.Value;
        visit.Assessment = model.Assessment.Trim();
        visit.ActionTaken = model.ActionTaken.Trim();

        await _db.SaveChangesAsync();
        return new VisitOperationResult(true, PatientId: visit.PatientId);
    }

    public async Task<VisitOperationResult> DeleteAsync(int id)
    {
        var visit = await _db.Visits
            .SingleOrDefaultAsync(candidate => candidate.VisitId == id);
        if (visit is null)
        {
            return new VisitOperationResult(false, "The visit could not be found.");
        }

        var hasFollowUps = await _db.FollowUps.AnyAsync(followUp => followUp.VisitId == id);
        var hasDispensedMedicine = await _db.MedicineDispensed.AnyAsync(item => item.VisitId == id);
        var hasCertificates = await _db.MedicalCertificates.AnyAsync(certificate => certificate.VisitId == id);
        if (hasFollowUps || hasDispensedMedicine || hasCertificates)
        {
            return new VisitOperationResult(false, RelatedRecordsDeleteMessage, visit.PatientId);
        }

        _db.Visits.Remove(visit);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return new VisitOperationResult(false, RelatedRecordsDeleteMessage, visit.PatientId);
        }

        return new VisitOperationResult(true, PatientId: visit.PatientId);
    }
}

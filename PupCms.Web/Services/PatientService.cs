using Microsoft.EntityFrameworkCore;
using PupCms.Web.Data;
using PupCms.Web.Models;
using PupCms.Web.Models.Enums;
using PupCms.Web.ViewModels;

namespace PupCms.Web.Services;

public sealed class PatientService : IPatientService
{
    private const string DuplicateIdNumberMessage = "This ID number is already registered.";
    private const string StudentIdClaimType = "IdNumber";

    private readonly ApplicationDbContext _db;

    public PatientService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Patient>> GetAllAsync(string? search)
    {
        IQueryable<Patient> query = _db.Patients.AsNoTracking();
        var terms = search?.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? [];

        foreach (var term in terms)
        {
            query = query.Where(patient =>
                patient.IdNumber.Contains(term)
                || patient.FirstName.Contains(term)
                || (patient.MiddleName != null && patient.MiddleName.Contains(term))
                || patient.LastName.Contains(term));
        }

        return await query
            .OrderBy(patient => patient.LastName)
            .ThenBy(patient => patient.FirstName)
            .ToListAsync();
    }

    public Task<Patient?> GetByIdAsync(int patientId)
    {
        return _db.Patients.AsNoTracking()
            .SingleOrDefaultAsync(patient => patient.PatientId == patientId);
    }

    public async Task<IReadOnlyList<PatientFollowUpViewModel>> GetFollowUpsAsync(int patientId)
    {
        var now = DateTime.Now;
        var overdue = await _db.FollowUps
            .Where(followUp => followUp.PatientId == patientId
                && followUp.Status == FollowUpStatus.Scheduled
                && followUp.ScheduledDate < now)
            .ToListAsync();
        foreach (var followUp in overdue)
        {
            followUp.Status = FollowUpStatus.Missed;
        }
        if (overdue.Count > 0)
        {
            await _db.SaveChangesAsync();
        }

        return await _db.FollowUps
            .AsNoTracking()
            .Where(followUp => followUp.PatientId == patientId)
            .OrderByDescending(followUp => followUp.ScheduledDate)
            .Select(followUp => new PatientFollowUpViewModel
            {
                FollowUpId = followUp.FollowUpId,
                VisitId = followUp.VisitId,
                ScheduledDate = followUp.ScheduledDate,
                Reason = followUp.Reason,
                Status = followUp.Status.ToString()
            })
            .ToListAsync();
    }

    public async Task<PatientOperationResult> CreateAsync(PatientFormViewModel model)
    {
        if (!StudentIdNumberRules.IsValid(model.IdNumber))
        {
            return new PatientOperationResult(false, "Enter a student ID in the format YYYY-12345-MN-0. The year cannot be in the future.");
        }

        if (model.DateOfBirth is null || model.DateOfBirth.Value.Date > DateTime.Today)
        {
            return new PatientOperationResult(false, "Date of birth cannot be in the future.");
        }

        if (!CollegeProgramCatalog.IsValid(model.College, model.Program))
        {
            return new PatientOperationResult(false, "Choose a program offered by the selected college.");
        }

        if (await IdNumberExistsAsync(model.IdNumber))
        {
            return new PatientOperationResult(false, DuplicateIdNumberMessage);
        }

        var patient = new Patient();
        UpdatePatient(patient, model);
        patient.UserId = await FindStudentUserIdAsync(patient.IdNumber);
        _db.Patients.Add(patient);
        await _db.SaveChangesAsync();

        return new PatientOperationResult(true, PatientId: patient.PatientId);
    }

    public async Task<PatientOperationResult> UpdateAsync(PatientFormViewModel model)
    {
        if (!StudentIdNumberRules.IsValid(model.IdNumber))
        {
            return new PatientOperationResult(false, "Enter a student ID in the format YYYY-12345-MN-0. The year cannot be in the future.");
        }

        if (model.DateOfBirth is null || model.DateOfBirth.Value.Date > DateTime.Today)
        {
            return new PatientOperationResult(false, "Date of birth cannot be in the future.");
        }

        if (!CollegeProgramCatalog.IsValid(model.College, model.Program))
        {
            return new PatientOperationResult(false, "Choose a program offered by the selected college.");
        }

        var patient = await _db.Patients
            .SingleOrDefaultAsync(candidate => candidate.PatientId == model.PatientId);
        if (patient is null)
        {
            return new PatientOperationResult(false, "This patient could not be found.");
        }

        if (await IdNumberExistsAsync(model.IdNumber, model.PatientId))
        {
            return new PatientOperationResult(false, DuplicateIdNumberMessage);
        }

        var previousIdNumber = patient.IdNumber;
        UpdatePatient(patient, model);
        var linkedUserId = await FindStudentUserIdAsync(patient.IdNumber);
        if (linkedUserId is not null)
        {
            patient.UserId = linkedUserId;
        }
        else if (!string.Equals(previousIdNumber, patient.IdNumber, StringComparison.Ordinal))
        {
            patient.UserId = null;
        }

        await _db.SaveChangesAsync();

        return new PatientOperationResult(true);
    }

    public async Task<PatientOperationResult> DeleteAsync(int patientId)
    {
        var patient = await _db.Patients
            .SingleOrDefaultAsync(candidate => candidate.PatientId == patientId);
        if (patient is null)
        {
            return new PatientOperationResult(false, "The requested patient could not be found.");
        }

        if (await _db.Visits.AnyAsync(visit => visit.PatientId == patientId))
        {
            var fullName = string.Join(' ', new[] { patient.FirstName, patient.MiddleName, patient.LastName }
                .Where(name => !string.IsNullOrWhiteSpace(name)));
            return new PatientOperationResult(false, $"{fullName} has visits and cannot be deleted.");
        }

        if (await _db.FollowUps.AnyAsync(followUp => followUp.PatientId == patientId)
            || await _db.MedicalCertificates.AnyAsync(certificate => certificate.PatientId == patientId))
        {
            return new PatientOperationResult(false, "This patient cannot be deleted because it has linked records.");
        }

        _db.Patients.Remove(patient);
        await _db.SaveChangesAsync();
        return new PatientOperationResult(true);
    }

    private Task<string?> FindStudentUserIdAsync(string idNumber) =>
        _db.UserClaims
            .Where(claim => claim.ClaimType == StudentIdClaimType && claim.ClaimValue == idNumber)
            .Select(claim => (string?)claim.UserId)
            .FirstOrDefaultAsync();

    public Task<bool> IdNumberExistsAsync(string idNumber, int? excludePatientId = null)
    {
        var normalizedIdNumber = idNumber.Trim();
        return _db.Patients.AnyAsync(patient =>
            patient.IdNumber == normalizedIdNumber
            && (!excludePatientId.HasValue || patient.PatientId != excludePatientId.Value));
    }

    private static void UpdatePatient(Patient patient, PatientFormViewModel model)
    {
        patient.IdNumber = model.IdNumber.Trim();
        patient.FirstName = model.FirstName.Trim();
        patient.MiddleName = model.MiddleName?.Trim();
        patient.LastName = model.LastName.Trim();
        patient.Sex = model.Sex.Trim();
        patient.DateOfBirth = model.DateOfBirth!.Value;
        patient.College = model.College.Trim();
        patient.Program = model.Program.Trim();
        patient.YearLevel = model.YearLevel;
        patient.ContactNo = model.ContactNo.Trim();
        patient.EmergencyContactName = model.EmergencyContactName.Trim();
        patient.EmergencyContactNo = model.EmergencyContactNo.Trim();
    }
}

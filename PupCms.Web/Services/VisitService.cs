using System.Data;
using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;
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
    private readonly IMedicineService _medicineService;

    public VisitService(ApplicationDbContext db, IMedicineService medicineService)
    {
        _db = db;
        _medicineService = medicineService;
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

    public async Task<PatientVisitDirectoryViewModel> GetPatientVisitDirectoryAsync(
        string? searchTerm,
        string? college,
        int? yearLevel)
    {
        var patientsWithVisits = _db.Patients
            .AsNoTracking()
            .Where(patient => patient.Visits.Any());
        var totalPatients = await patientsWithVisits.CountAsync();
        var yearLevels = await patientsWithVisits
            .Select(patient => patient.YearLevel)
            .Distinct()
            .OrderBy(level => level)
            .ToListAsync();

        IQueryable<Patient> filteredPatients = patientsWithVisits;
        var terms = searchTerm?.Split(
            ' ',
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? [];
        foreach (var term in terms)
        {
            filteredPatients = filteredPatients.Where(patient =>
                patient.IdNumber.Contains(term)
                || patient.FirstName.Contains(term)
                || (patient.MiddleName != null && patient.MiddleName.Contains(term))
                || patient.LastName.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(college))
        {
            filteredPatients = filteredPatients.Where(patient => patient.College == college);
        }

        if (yearLevel.HasValue)
        {
            filteredPatients = filteredPatients.Where(patient => patient.YearLevel == yearLevel.Value);
        }

        var patients = await filteredPatients
            .Select(patient => new PatientVisitDirectoryRowViewModel
            {
                PatientId = patient.PatientId,
                IdNumber = patient.IdNumber,
                FullName = patient.FirstName
                    + (patient.MiddleName == null || patient.MiddleName == ""
                        ? " "
                        : " " + patient.MiddleName + " ")
                    + patient.LastName,
                College = patient.College,
                Program = patient.Program,
                YearLevel = patient.YearLevel,
                LastVisitDate = patient.Visits.Max(visit => visit.VisitDate)
            })
            .OrderByDescending(patient => patient.LastVisitDate)
            .ThenBy(patient => patient.FullName)
            .ToListAsync();

        return new PatientVisitDirectoryViewModel
        {
            SearchTerm = searchTerm,
            College = college,
            YearLevel = yearLevel,
            TotalPatients = totalPatients,
            Colleges = CollegeProgramCatalog.Colleges
                .Select(item => new SelectListItem
                {
                    Value = item.Code,
                    Text = item.DisplayName
                })
                .ToList(),
            YearLevels = yearLevels
                .Select(level => new SelectListItem
                {
                    Value = level.ToString(CultureInfo.InvariantCulture),
                    Text = level.ToString(CultureInfo.InvariantCulture)
                })
                .ToList(),
            Patients = patients
        };
    }

    public async Task<VisitDetailsViewModel?> GetVisitByIdAsync(int id)
    {
        await FollowUpStatusUpdater.UpdateAsync(_db, DateTime.Now);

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
                ActionTaken = visit.ActionTaken,
                DispensedMedicines = visit.MedicinesDispensed
                    .OrderBy(item => item.DispensedId)
                    .Select(item => new DispensedMedicineViewModel
                    {
                        MedicineId = item.MedicineId,
                        Quantity = item.Quantity
                    })
                    .ToList()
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
        var patientName = await GetPatientNameAsync(model.PatientId);
        if (patientName is null)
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

        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            _db.Visits.Add(visit);
            await _db.SaveChangesAsync();

            var dispensingResult = await _medicineService.SaveDispensedMedicinesAsync(
                visit.VisitId,
                model.DispensedMedicines);
            if (!dispensingResult.Succeeded)
            {
                await transaction.RollbackAsync();
                _db.ChangeTracker.Clear();
                return CreateDispensingFailure(dispensingResult, patientName, model.PatientId);
            }

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            _db.ChangeTracker.Clear();
            throw;
        }

        return new VisitOperationResult(
            true,
            PatientId: visit.PatientId,
            VisitId: visit.VisitId,
            PatientName: patientName);
    }

    public async Task<VisitOperationResult> UpdateAsync(VisitEditViewModel model)
    {
        var visit = await _db.Visits
            .SingleOrDefaultAsync(candidate => candidate.VisitId == model.VisitId);
        if (visit is null)
        {
            return new VisitOperationResult(false, "The visit could not be found.");
        }

        var patientName = await GetPatientNameAsync(visit.PatientId);
        if (patientName is null)
        {
            return new VisitOperationResult(false, "The patient for this visit could not be found.");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            visit.VisitDate = model.VisitDate!.Value;
            visit.Complaint = model.Complaint.Trim();
            visit.Temperature = model.Temperature!.Value;
            visit.BloodPressure = model.BloodPressure.Trim();
            visit.PulseRate = model.PulseRate!.Value;
            visit.Assessment = model.Assessment.Trim();
            visit.ActionTaken = model.ActionTaken.Trim();

            var dispensingResult = await _medicineService.SaveDispensedMedicinesAsync(
                visit.VisitId,
                model.DispensedMedicines);
            if (!dispensingResult.Succeeded)
            {
                await transaction.RollbackAsync();
                _db.ChangeTracker.Clear();
                return CreateDispensingFailure(dispensingResult, patientName, visit.PatientId);
            }

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            _db.ChangeTracker.Clear();
            throw;
        }

        return new VisitOperationResult(
            true,
            PatientId: visit.PatientId,
            PatientName: patientName);
    }

    private static VisitOperationResult CreateDispensingFailure(
        MedicineDispensingResult dispensingResult,
        string patientName,
        int patientId)
    {
        var fieldErrors = dispensingResult.Errors
            .Select(error => new VisitFieldError(
                $"{nameof(VisitFormViewModel.DispensedMedicines)}[{error.RowIndex}].{error.Field}",
                error.Message))
            .ToList();

        return new VisitOperationResult(
            false,
            dispensingResult.ErrorMessage,
            patientId,
            FieldErrors: fieldErrors,
            PatientName: patientName);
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

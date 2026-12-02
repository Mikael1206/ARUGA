using Microsoft.EntityFrameworkCore;
using PupCms.Web.Data;
using PupCms.Web.Models;
using PupCms.Web.ViewModels;

namespace PupCms.Web.Services;

public sealed class PatientService : IPatientService
{
    private const string DuplicateIdNumberMessage = "This ID number is already registered.";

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

    public async Task<PatientOperationResult> CreateAsync(PatientFormViewModel model)
    {
        if (await IdNumberExistsAsync(model.IdNumber))
        {
            return new PatientOperationResult(false, DuplicateIdNumberMessage);
        }

        var patient = new Patient();
        UpdatePatient(patient, model);
        _db.Patients.Add(patient);
        await _db.SaveChangesAsync();

        return new PatientOperationResult(true);
    }

    public async Task<PatientOperationResult> UpdateAsync(PatientFormViewModel model)
    {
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

        UpdatePatient(patient, model);
        await _db.SaveChangesAsync();

        return new PatientOperationResult(true);
    }

    public async Task<bool> DeleteAsync(int patientId)
    {
        var patient = await _db.Patients
            .SingleOrDefaultAsync(candidate => candidate.PatientId == patientId);
        if (patient is null)
        {
            return false;
        }

        _db.Patients.Remove(patient);
        await _db.SaveChangesAsync();
        return true;
    }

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

using PupCms.Web.Models;
using PupCms.Web.ViewModels;

namespace PupCms.Web.Services;

public sealed record PatientOperationResult(bool Succeeded, string? ErrorMessage = null, int? PatientId = null);

public interface IPatientService
{
    Task<IReadOnlyList<Patient>> GetAllAsync(string? search);
    Task<Patient?> GetByIdAsync(int patientId);
    Task<PatientHistoryViewModel?> GetPatientHistoryAsync(int patientId);
    Task<IReadOnlyList<PatientFollowUpViewModel>> GetFollowUpsAsync(int patientId);
    Task<PatientOperationResult> CreateAsync(PatientFormViewModel model);
    Task<PatientOperationResult> UpdateAsync(PatientFormViewModel model);
    Task<PatientOperationResult> DeleteAsync(int patientId);
    Task<bool> IdNumberExistsAsync(string idNumber, int? excludePatientId = null);
}

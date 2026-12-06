using PupCms.Web.ViewModels;

namespace PupCms.Web.Services;

public sealed record VisitOperationResult(
    bool Succeeded,
    string? ErrorMessage = null,
    int? PatientId = null,
    int? VisitId = null);

public interface IVisitService
{
    Task<VisitListViewModel?> GetVisitsByPatientAsync(int patientId);
    Task<VisitDetailsViewModel?> GetVisitByIdAsync(int id);
    Task<VisitEditViewModel?> GetVisitForEditAsync(int id);
    Task<VisitDeleteViewModel?> GetVisitForDeleteAsync(int id);
    Task<string?> GetPatientNameAsync(int patientId);
    Task<VisitOperationResult> CreateAsync(VisitCreateViewModel model, string clinicianId);
    Task<VisitOperationResult> UpdateAsync(VisitEditViewModel model);
    Task<VisitOperationResult> DeleteAsync(int id);
}

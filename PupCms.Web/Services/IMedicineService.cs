using PupCms.Web.ViewModels;

namespace PupCms.Web.Services;

public sealed record MedicineOperationResult(
    bool Succeeded,
    string? ErrorMessage = null,
    bool NotFound = false,
    string? MedicineName = null);

public interface IMedicineService
{
    Task<IReadOnlyList<MedicineListItemViewModel>> GetListAsync(string? searchText, string? filter);
    Task<bool> HasAnyMedicinesAsync();
    Task<MedicineFormViewModel?> GetByIdAsync(int medicineId);
    Task<MedicineOperationResult> CreateAsync(MedicineFormViewModel model);
    Task<MedicineOperationResult> UpdateAsync(MedicineFormViewModel model);
    Task<MedicineOperationResult> DeleteAsync(int medicineId);
}

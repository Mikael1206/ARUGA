using PupCms.Web.ViewModels;

namespace PupCms.Web.Services;

public sealed record MedicineOperationResult(
    bool Succeeded,
    string? ErrorMessage = null,
    bool NotFound = false,
    string? MedicineName = null,
    int? MedicineId = null);

public sealed record MedicineDispensingError(int RowIndex, string Field, string Message);

public sealed record MedicineDispensingResult(
    bool Succeeded,
    IReadOnlyList<MedicineDispensingError> Errors,
    string? ErrorMessage = null);

public interface IMedicineService
{
    Task<IReadOnlyList<MedicineListItemViewModel>> GetListAsync(string? searchText, string? filter);
    Task<IReadOnlyList<MedicineListItemViewModel>> GetLowStockAsync();
    Task<IReadOnlyList<MedicineListItemViewModel>> GetExpiringSoonAsync(DateTime? asOfDate = null);
    Task<int> GetLowStockCountAsync();
    Task<bool> HasAnyMedicinesAsync();
    Task<MedicineFormViewModel?> GetByIdAsync(int medicineId);
    Task<MedicineDispensingResult> SaveDispensedMedicinesAsync(
        int visitId,
        IReadOnlyList<DispensedMedicineViewModel> items);
    Task<MedicineOperationResult> CreateAsync(MedicineFormViewModel model);
    Task<MedicineOperationResult> UpdateAsync(MedicineFormViewModel model);
    Task<MedicineOperationResult> DeleteAsync(int medicineId);
}

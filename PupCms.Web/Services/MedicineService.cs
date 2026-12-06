using Microsoft.EntityFrameworkCore;
using PupCms.Web.Data;
using PupCms.Web.Messages;
using PupCms.Web.Models;
using PupCms.Web.ViewModels;

namespace PupCms.Web.Services;

public sealed class MedicineService : IMedicineService
{
    private const int MaximumQuantity = 100000;
    private readonly ApplicationDbContext _db;

    public MedicineService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<MedicineListItemViewModel>> GetListAsync(
        string? searchText,
        string? filter)
    {
        var medicines = await _db.Medicines
            .AsNoTracking()
            .OrderBy(medicine => medicine.Name)
            .ToListAsync();

        var today = DateTime.Today;
        var search = searchText?.Trim();
        var hasNumericId = int.TryParse(search, out var medicineId);
        var selectedFilter = NormalizeFilter(filter);

        return medicines
            .Select(medicine => ToListItem(medicine, today))
            .Where(item =>
                string.IsNullOrEmpty(search)
                || item.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
                || (hasNumericId && item.MedicineId == medicineId))
            .Where(item => selectedFilter == "all" || MatchesFilter(item.Status, selectedFilter))
            .ToList();
    }

    public Task<bool> HasAnyMedicinesAsync() => _db.Medicines.AnyAsync();

    public Task<MedicineFormViewModel?> GetByIdAsync(int medicineId)
    {
        return _db.Medicines
            .AsNoTracking()
            .Where(medicine => medicine.MedicineId == medicineId)
            .Select(medicine => new MedicineFormViewModel
            {
                MedicineId = medicine.MedicineId,
                Name = medicine.Name,
                Unit = medicine.Unit,
                StockQuantity = medicine.StockQuantity,
                ReorderLevel = medicine.ReorderLevel,
                ExpiryDate = medicine.ExpiryDate
            })
            .SingleOrDefaultAsync();
    }

    public async Task<MedicineOperationResult> CreateAsync(MedicineFormViewModel model)
    {
        if (!IsValid(model))
        {
            return new MedicineOperationResult(false, MedicineMessages.CreateFailed);
        }

        var medicine = new Medicine();
        ApplyForm(medicine, model);
        _db.Medicines.Add(medicine);
        await _db.SaveChangesAsync();

        return new MedicineOperationResult(true, MedicineName: medicine.Name);
    }

    public async Task<MedicineOperationResult> UpdateAsync(MedicineFormViewModel model)
    {
        if (!IsValid(model))
        {
            return new MedicineOperationResult(false, MedicineMessages.UpdateFailed);
        }

        var medicine = await _db.Medicines
            .SingleOrDefaultAsync(candidate => candidate.MedicineId == model.MedicineId);
        if (medicine is null)
        {
            return new MedicineOperationResult(false, MedicineMessages.NotFound, NotFound: true);
        }

        ApplyForm(medicine, model);
        await _db.SaveChangesAsync();
        return new MedicineOperationResult(true, MedicineName: medicine.Name);
    }

    public async Task<MedicineOperationResult> DeleteAsync(int medicineId)
    {
        var medicine = await _db.Medicines
            .SingleOrDefaultAsync(candidate => candidate.MedicineId == medicineId);
        if (medicine is null)
        {
            return new MedicineOperationResult(false, MedicineMessages.NotFound, NotFound: true);
        }

        if (await _db.MedicineDispensed.AnyAsync(dispensed => dispensed.MedicineId == medicineId))
        {
            return new MedicineOperationResult(
                false,
                string.Format(MedicineMessages.CannotDeleteDispensed, medicine.Name));
        }

        _db.Medicines.Remove(medicine);
        await _db.SaveChangesAsync();
        return new MedicineOperationResult(true, MedicineName: medicine.Name);
    }

    private static MedicineListItemViewModel ToListItem(Medicine medicine, DateTime today)
    {
        var (status, statusClass) = GetStatus(medicine, today);
        return new MedicineListItemViewModel
        {
            MedicineId = medicine.MedicineId,
            Name = medicine.Name,
            Unit = medicine.Unit,
            StockQuantity = medicine.StockQuantity,
            ReorderLevel = medicine.ReorderLevel,
            ExpiryDate = medicine.ExpiryDate,
            Status = status,
            StatusClass = statusClass
        };
    }

    private static (string Status, string StatusClass) GetStatus(Medicine medicine, DateTime today)
    {
        if (medicine.ExpiryDate.Date < today)
        {
            return ("Expired", "bg-danger");
        }

        if (medicine.StockQuantity == 0)
        {
            return ("Out of stock", "bg-danger");
        }

        if (medicine.StockQuantity <= medicine.ReorderLevel)
        {
            return ("Low stock", "bg-warning text-dark");
        }

        if (medicine.ExpiryDate.Date <= today.AddDays(30))
        {
            return ("Expiring soon", "bg-warning text-dark");
        }

        return ("In stock", "bg-success");
    }

    private static bool MatchesFilter(string status, string filter) =>
        filter switch
        {
            "low-stock" => status == "Low stock",
            "expiring-soon" => status == "Expiring soon",
            "expired" => status == "Expired",
            _ => true
        };

    private static string NormalizeFilter(string? filter) =>
        filter is "low-stock" or "expiring-soon" or "expired" ? filter : "all";

    private static bool IsValid(MedicineFormViewModel model) =>
        !string.IsNullOrWhiteSpace(model.Name)
        && !string.IsNullOrWhiteSpace(model.Unit)
        && model.StockQuantity is >= 0 and <= MaximumQuantity
        && model.ReorderLevel is >= 0 and <= MaximumQuantity
        && model.ExpiryDate.HasValue
        && model.ExpiryDate.Value.Date >= DateTime.Today;

    private static void ApplyForm(Medicine medicine, MedicineFormViewModel model)
    {
        medicine.Name = model.Name.Trim();
        medicine.Unit = model.Unit.Trim();
        medicine.StockQuantity = model.StockQuantity!.Value;
        medicine.ReorderLevel = model.ReorderLevel!.Value;
        medicine.ExpiryDate = model.ExpiryDate!.Value.Date;
    }
}

using System.Data;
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

    public async Task<IReadOnlyList<MedicineListItemViewModel>> GetLowStockAsync()
    {
        var today = DateTime.Today;
        var medicines = await _db.Medicines
            .AsNoTracking()
            .Where(medicine => medicine.StockQuantity <= medicine.ReorderLevel)
            .OrderBy(medicine => medicine.StockQuantity)
            .ThenBy(medicine => medicine.Name)
            .ToListAsync();

        return medicines
            .Select(medicine => ToListItem(medicine, today))
            .ToList();
    }

    public async Task<IReadOnlyList<MedicineListItemViewModel>> GetExpiringSoonAsync(
        DateTime? asOfDate = null)
    {
        var today = (asOfDate ?? DateTime.Today).Date;
        var throughDate = today.AddDays(30);
        var medicines = await _db.Medicines
            .AsNoTracking()
            // Deliberately omit a lower bound so expired medicines remain visible.
            .Where(medicine => medicine.ExpiryDate.Date <= throughDate)
            .OrderBy(medicine => medicine.ExpiryDate.Date)
            .ThenBy(medicine => medicine.Name)
            .ToListAsync();

        return medicines
            .Select(medicine => ToListItem(medicine, today))
            .ToList();
    }

    public Task<int> GetLowStockCountAsync() =>
        _db.Medicines.CountAsync(medicine => medicine.StockQuantity <= medicine.ReorderLevel);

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

    public async Task<MedicineDispensingResult> SaveDispensedMedicinesAsync(
        int visitId,
        IReadOnlyList<DispensedMedicineViewModel> items)
    {
        await using var transaction = _db.Database.CurrentTransaction is null
            ? await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable)
            : null;

        try
        {
            if (!await _db.Visits.AnyAsync(visit => visit.VisitId == visitId))
            {
                if (transaction is not null)
                {
                    await transaction.RollbackAsync();
                }

                return new MedicineDispensingResult(
                    false,
                    [],
                    DispensingMessages.VisitNotFound);
            }

            var errors = new List<MedicineDispensingError>();
            var requestedRows = new List<(int RowIndex, int MedicineId, int Quantity)>();
            for (var index = 0; index < items.Count; index++)
            {
                var item = items[index];
                if (item.MedicineId is null && item.Quantity is null)
                {
                    continue;
                }

                if (item.MedicineId is null or <= 0)
                {
                    errors.Add(new MedicineDispensingError(
                        index,
                        nameof(item.MedicineId),
                        DispensingMessages.ChooseMedicine));
                }

                if (item.Quantity is null)
                {
                    errors.Add(new MedicineDispensingError(
                        index,
                        nameof(item.Quantity),
                        DispensingMessages.EnterQuantity));
                }
                else if (item.Quantity <= 0)
                {
                    errors.Add(new MedicineDispensingError(
                        index,
                        nameof(item.Quantity),
                        DispensingMessages.PositiveQuantity));
                }

                if (item.MedicineId is > 0 && item.Quantity is > 0)
                {
                    requestedRows.Add((index, item.MedicineId.Value, item.Quantity.Value));
                }
            }

            if (errors.Count > 0)
            {
                if (transaction is not null)
                {
                    await transaction.RollbackAsync();
                }

                return new MedicineDispensingResult(false, errors);
            }

            var existingRows = await _db.MedicineDispensed
                .Where(item => item.VisitId == visitId)
                .ToListAsync();
            var existingTotals = existingRows
                .GroupBy(item => item.MedicineId)
                .ToDictionary(group => group.Key, group => group.Sum(item => (long)item.Quantity));
            var requestedTotals = requestedRows
                .GroupBy(item => item.MedicineId)
                .ToDictionary(group => group.Key, group => group.Sum(item => (long)item.Quantity));
            var medicineIds = existingTotals.Keys
                .Union(requestedTotals.Keys)
                .ToArray();
            var medicines = await _db.Medicines
                .Where(medicine => medicineIds.Contains(medicine.MedicineId))
                .ToDictionaryAsync(medicine => medicine.MedicineId);

            foreach (var requestedGroup in requestedRows.GroupBy(row => row.MedicineId))
            {
                if (medicines.ContainsKey(requestedGroup.Key))
                {
                    continue;
                }

                errors.AddRange(requestedGroup.Select(row => new MedicineDispensingError(
                    row.RowIndex,
                    nameof(DispensedMedicineViewModel.MedicineId),
                    DispensingMessages.ChooseMedicine)));
            }

            if (errors.Count > 0)
            {
                if (transaction is not null)
                {
                    await transaction.RollbackAsync();
                }

                return new MedicineDispensingResult(false, errors);
            }

            var today = DateTime.Today;
            foreach (var medicineId in medicineIds)
            {
                if (!medicines.TryGetValue(medicineId, out var medicine))
                {
                    throw new InvalidOperationException(
                        $"A dispensed medicine record references missing medicine {medicineId}.");
                }

                var previousQuantity = existingTotals.GetValueOrDefault(medicineId);
                var requestedQuantity = requestedTotals.GetValueOrDefault(medicineId);
                var quantityChange = requestedQuantity - previousQuantity;
                if (quantityChange <= 0)
                {
                    continue;
                }

                if (medicine.ExpiryDate.Date < today)
                {
                    errors.AddRange(requestedRows
                        .Where(row => row.MedicineId == medicineId)
                        .Select(row => new MedicineDispensingError(
                            row.RowIndex,
                            nameof(DispensedMedicineViewModel.MedicineId),
                            DispensingMessages.ExpiredMedicine(medicine.Name))));
                }
                else if (quantityChange > medicine.StockQuantity)
                {
                    errors.AddRange(requestedRows
                        .Where(row => row.MedicineId == medicineId)
                        .Select(row => new MedicineDispensingError(
                            row.RowIndex,
                            nameof(DispensedMedicineViewModel.Quantity),
                            DispensingMessages.InsufficientStock(
                                medicine.StockQuantity,
                                medicine.Unit,
                                medicine.Name))));
                }
            }

            if (errors.Count > 0)
            {
                if (transaction is not null)
                {
                    await transaction.RollbackAsync();
                }

                return new MedicineDispensingResult(false, errors);
            }

            foreach (var medicineId in medicineIds)
            {
                var medicine = medicines[medicineId];
                var quantityChange =
                    requestedTotals.GetValueOrDefault(medicineId)
                    - existingTotals.GetValueOrDefault(medicineId);
                var updatedStock = medicine.StockQuantity - quantityChange;
                if (updatedStock is < 0 or > int.MaxValue)
                {
                    throw new InvalidOperationException(
                        $"Stock for {medicine.Name} would be outside the supported range.");
                }

                medicine.StockQuantity = (int)updatedStock;
            }

            _db.MedicineDispensed.RemoveRange(existingRows);
            _db.MedicineDispensed.AddRange(requestedRows.Select(row => new MedicineDispensed
            {
                VisitId = visitId,
                MedicineId = row.MedicineId,
                Quantity = row.Quantity
            }));

            await _db.SaveChangesAsync();
            if (transaction is not null)
            {
                await transaction.CommitAsync();
            }

            return new MedicineDispensingResult(true, []);
        }
        catch
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync();
            }

            throw;
        }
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

        return new MedicineOperationResult(true, MedicineName: medicine.Name, MedicineId: medicine.MedicineId);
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
        return new MedicineOperationResult(true, MedicineName: medicine.Name, MedicineId: medicine.MedicineId);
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
        return new MedicineOperationResult(true, MedicineName: medicine.Name, MedicineId: medicine.MedicineId);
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

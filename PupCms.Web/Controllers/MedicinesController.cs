using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PupCms.Web.Messages;
using PupCms.Web.Models;
using PupCms.Web.Services;
using PupCms.Web.ViewModels;

namespace PupCms.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public sealed class MedicinesController : Controller
{
    private readonly IMedicineService _medicineService;
    private readonly IAuditService _auditService;

    public MedicinesController(IMedicineService medicineService, IAuditService auditService)
    {
        _medicineService = medicineService;
        _auditService = auditService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? searchText, string? filter)
    {
        var selectedFilter = NormalizeFilter(filter);
        var model = new MedicineListViewModel
        {
            Items = await _medicineService.GetListAsync(searchText, selectedFilter),
            SearchText = searchText,
            SelectedFilter = selectedFilter,
            HasAnyMedicines = await _medicineService.HasAnyMedicinesAsync()
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Alerts()
    {
        var model = new MedicineAlertsViewModel
        {
            LowStock = await _medicineService.GetLowStockAsync(),
            ExpiringSoon = await _medicineService.GetExpiringSoonAsync()
        };

        return View(model);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new MedicineFormViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MedicineFormViewModel model)
    {
        NormalizeBindingErrors();
        if (ModelState.IsValid && model.ExpiryDate!.Value.Date < DateTime.Today)
        {
            ModelState.AddModelError(
                nameof(model.ExpiryDate),
                MedicineMessages.ExpiryDateMustBeTodayOrLater);
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _medicineService.CreateAsync(model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? MedicineMessages.CreateFailed);
            return View(model);
        }

        TempData["SuccessMessage"] = MedicineMessages.MedicineAdded(result.MedicineName ?? model.Name);
        await LogEntityAsync("Created", "Medicine", result.MedicineId?.ToString());

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _medicineService.GetByIdAsync(id);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(MedicineFormViewModel model)
    {
        NormalizeBindingErrors();
        if (ModelState.IsValid && model.ExpiryDate!.Value.Date < DateTime.Today)
        {
            ModelState.AddModelError(
                nameof(model.ExpiryDate),
                MedicineMessages.ExpiryDateMustBeTodayOrLater);
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _medicineService.UpdateAsync(model);
        if (result.NotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? MedicineMessages.UpdateFailed);
            return View(model);
        }

        TempData["SuccessMessage"] = MedicineMessages.SavedChanges;
        await LogEntityAsync("Updated", "Medicine", result.MedicineId?.ToString());

        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _medicineService.DeleteAsync(id);
        if (result.NotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? MedicineMessages.DeleteFailed;
            return RedirectToAction(nameof(Index));
        }

        TempData["SuccessMessage"] = MedicineMessages.MedicineDeleted(result.MedicineName ?? "Medicine");
        await LogEntityAsync("Deleted", "Medicine", result.MedicineId?.ToString());
        return RedirectToAction(nameof(Index));
    }

    private void NormalizeBindingErrors()
    {
        ReplaceConversionError(
            nameof(MedicineFormViewModel.StockQuantity),
            string.Format(MedicineMessages.WholeNumber, "Stock quantity"));
        ReplaceConversionError(
            nameof(MedicineFormViewModel.ReorderLevel),
            string.Format(MedicineMessages.WholeNumber, "Restock level"));
        ReplaceConversionError(
            nameof(MedicineFormViewModel.ExpiryDate),
            MedicineMessages.ValidDate);
    }

    private void ReplaceConversionError(string propertyName, string message)
    {
        var entry = ModelState[propertyName];
        if (entry?.Errors.Any(error => error.Exception is not null) != true)
        {
            return;
        }

        entry.Errors.Clear();
        ModelState.AddModelError(propertyName, message);
    }

    private static string NormalizeFilter(string? filter) =>
        filter is "low-stock" or "expiring-soon" or "expired" ? filter : "all";

    private async Task LogEntityAsync(string action, string entityName, string? entityId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrWhiteSpace(userId) && !string.IsNullOrWhiteSpace(entityId))
        {
            await _auditService.LogAsync(userId, action, entityName, entityId);
        }
    }
}

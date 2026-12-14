using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PupCms.Web.Models;
using PupCms.Web.Messages;
using PupCms.Web.Services;
using PupCms.Web.ViewModels;

namespace PupCms.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public sealed class VisitsController : Controller
{
    private readonly IVisitService _visitService;
    private readonly IMedicineService _medicineService;
    private readonly IAuditService _auditService;

    public VisitsController(IVisitService visitService, IMedicineService medicineService, IAuditService auditService)
    {
        _visitService = visitService;
        _medicineService = medicineService;
        _auditService = auditService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? searchTerm, string? college, int? yearLevel)
    {
        var model = await _visitService.GetPatientVisitDirectoryAsync(searchTerm, college, yearLevel);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Patient(int patientId)
    {
        var model = await _visitService.GetVisitsByPatientAsync(patientId);
        if (model is null)
        {
            TempData["ErrorMessage"] = "The requested patient could not be found.";
            return RedirectToAction("Index", "Patients");
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int patientId)
    {
        var patientName = await _visitService.GetPatientNameAsync(patientId);
        if (patientName is null)
        {
            TempData["ErrorMessage"] = "The requested patient could not be found.";
            return RedirectToAction("Index", "Patients");
        }

        var model = new VisitCreateViewModel
        {
            PatientId = patientId,
            PatientName = patientName,
            VisitDate = DateTime.Today,
            DispensedMedicines = [new()]
        };
        await PopulateMedicineOptionsAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VisitCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return await ReturnCreateViewAsync(model);
        }

        var clinicianId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(clinicianId))
        {
            return Challenge();
        }

        var result = await _visitService.CreateAsync(model, clinicianId);
        if (!result.Succeeded)
        {
            model.PatientName = await _visitService.GetPatientNameAsync(model.PatientId) ?? string.Empty;
            if (string.IsNullOrEmpty(model.PatientName))
            {
                TempData["ErrorMessage"] = result.ErrorMessage ?? "The visit could not be created.";
                return RedirectToAction("Index", "Patients");
            }

            AddOperationErrors(result);
            await PopulateMedicineOptionsAsync(model);
            return View(model);
        }

        TempData["SuccessMessage"] = GetSuccessMessage(result);
        await LogEntityAsync("Created", "Visit", result.VisitId?.ToString());
        return result.VisitId is int visitId
            ? RedirectToAction(nameof(Details), new { id = visitId })
            : RedirectToAction(nameof(Patient), new { patientId = result.PatientId });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var model = await _visitService.GetVisitByIdAsync(id);
        if (model is null)
        {
            TempData["ErrorMessage"] = "The requested visit could not be found.";
            return RedirectToAction("Index", "Patients");
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _visitService.GetVisitForEditAsync(id);
        if (model is null)
        {
            TempData["ErrorMessage"] = "The requested visit could not be found.";
            return RedirectToAction("Index", "Patients");
        }

        await PopulateMedicineOptionsAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(VisitEditViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return await ReturnEditViewAsync(model);
        }

        var result = await _visitService.UpdateAsync(model);
        if (!result.Succeeded)
        {
            var existingVisit = await _visitService.GetVisitForEditAsync(model.VisitId);
            if (existingVisit is null)
            {
                TempData["ErrorMessage"] = result.ErrorMessage ?? "The visit could not be updated.";
                return RedirectToAction("Index", "Patients");
            }

            model.PatientId = existingVisit.PatientId;
            model.PatientName = existingVisit.PatientName;
            AddOperationErrors(result);
            await PopulateMedicineOptionsAsync(model);
            return View(model);
        }

        TempData["SuccessMessage"] = GetSuccessMessage(result);
        await LogEntityAsync("Updated", "Visit", model.VisitId.ToString());
        return RedirectToAction(nameof(Patient), new { patientId = result.PatientId });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var model = await _visitService.GetVisitForDeleteAsync(id);
        if (model is null)
        {
            TempData["ErrorMessage"] = "The requested visit could not be found.";
            return RedirectToAction("Index", "Patients");
        }

        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(VisitDeleteViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "The delete request was invalid.";
            return RedirectToAction("Index", "Patients");
        }

        var result = await _visitService.DeleteAsync(model.VisitId);
        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? "The visit could not be deleted.";
            return result.PatientId is int patientId
                ? RedirectToAction(nameof(Patient), new { patientId })
                : RedirectToAction("Index", "Patients");
        }

        TempData["SuccessMessage"] = "Visit deleted successfully.";
        await LogEntityAsync("Deleted", "Visit", model.VisitId.ToString());
        return RedirectToAction(nameof(Patient), new { patientId = result.PatientId });
    }

    private async Task<IActionResult> ReturnCreateViewAsync(VisitCreateViewModel model)
    {
        model.PatientName = await _visitService.GetPatientNameAsync(model.PatientId) ?? string.Empty;
        if (string.IsNullOrEmpty(model.PatientName))
        {
            TempData["ErrorMessage"] = "The requested patient could not be found.";
            return RedirectToAction("Index", "Patients");
        }

        await PopulateMedicineOptionsAsync(model);
        return View(model);
    }

    private async Task<IActionResult> ReturnEditViewAsync(VisitEditViewModel model)
    {
        var existingVisit = await _visitService.GetVisitForEditAsync(model.VisitId);
        if (existingVisit is null)
        {
            TempData["ErrorMessage"] = "The requested visit could not be found.";
            return RedirectToAction("Index", "Patients");
        }

        model.PatientId = existingVisit.PatientId;
        model.PatientName = existingVisit.PatientName;
        await PopulateMedicineOptionsAsync(model);
        return View(model);
    }

    private async Task PopulateMedicineOptionsAsync(VisitFormViewModel model)
    {
        var medicines = await _medicineService.GetListAsync(null, "all");
        model.MedicineOptions = medicines
            .Select(medicine => new SelectListItem
            {
                Value = medicine.MedicineId.ToString(),
                Text = $"{medicine.Name} ({medicine.StockQuantity} {medicine.Unit})"
                    + (medicine.Status == "Expired" ? " - Expired" : string.Empty)
            })
            .ToList();
    }

    private void AddOperationErrors(VisitOperationResult result)
    {
        if (result.FieldErrors is { Count: > 0 })
        {
            foreach (var error in result.FieldErrors)
            {
                ModelState.AddModelError(error.Field, error.Message);
            }

            return;
        }

        ModelState.AddModelError(
            string.Empty,
            result.ErrorMessage ?? DispensingMessages.SaveFailed);
    }

    private static string GetSuccessMessage(VisitOperationResult result)
    {
        if (result.PatientName is null)
        {
            throw new InvalidOperationException("A successful visit result must include the patient name.");
        }

        return DispensingMessages.VisitSaved(result.PatientName);
    }

    private async Task LogEntityAsync(string action, string entityName, string? entityId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrWhiteSpace(userId) && !string.IsNullOrWhiteSpace(entityId))
        {
            await _auditService.LogAsync(userId, action, entityName, entityId);
        }
    }
}

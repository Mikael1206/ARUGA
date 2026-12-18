using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PupCms.Web.Models;
using PupCms.Web.Services;
using PupCms.Web.ViewModels;

namespace PupCms.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public sealed class PatientsController : Controller
{
    private const string DuplicateIdNumberMessage = "This ID number is already registered.";
    private readonly IPatientService _patientService;
    private readonly IAuditService _auditService;

    public PatientsController(IPatientService patientService, IAuditService auditService)
    {
        _patientService = patientService;
        _auditService = auditService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? searchTerm)
    {
        var model = new PatientListViewModel
        {
            SearchTerm = searchTerm,
            Patients = await _patientService.GetAllAsync(searchTerm)
        };

        return View(model);
    }

    [HttpGet]
    public IActionResult Create()
    {
        PopulateAcademicOptions();
        return View(new PatientFormViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PatientFormViewModel model)
    {
        if (!CollegeProgramCatalog.IsValid(model.College, model.Program))
        {
            ModelState.AddModelError(nameof(model.Program), "Choose a program offered by the selected college.");
        }

        if (!ModelState.IsValid)
        {
            PopulateAcademicOptions(model.College);
            return View(model);
        }

        var result = await _patientService.CreateAsync(model);
        if (!result.Succeeded)
        {
            if (result.ErrorMessage == DuplicateIdNumberMessage)
            {
                ModelState.AddModelError(nameof(model.IdNumber), DuplicateIdNumberMessage);
                return View(model);
            }

            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "The patient could not be created.");
            return View(model);
        }

        TempData["SuccessMessage"] = "Patient added successfully.";
        await LogEntityAsync("Created", "Patient", result.PatientId?.ToString());

        return result.PatientId is int patientId
            ? RedirectToAction(nameof(Details), new { id = patientId })
            : RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var patient = await _patientService.GetByIdAsync(id);
        if (patient is null)
        {
            TempData["ErrorMessage"] = "The requested patient could not be found.";
            return RedirectToAction(nameof(Index));
        }

        return View(patient);
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> History(int id)
    {
        var history = await _patientService.GetPatientHistoryAsync(id);
        if (history is null)
        {
            return NotFound();
        }

        return View(history);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var patient = await _patientService.GetByIdAsync(id);
        if (patient is null)
        {
            TempData["ErrorMessage"] = "The requested patient could not be found.";
            return RedirectToAction(nameof(Index));
        }

        var model = ToFormViewModel(patient);
        model.FollowUps = await _patientService.GetFollowUpsAsync(id);
        PopulateAcademicOptions(model.College);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(PatientFormViewModel model)
    {
        if (!CollegeProgramCatalog.IsValid(model.College, model.Program))
        {
            ModelState.AddModelError(nameof(model.Program), "Choose a program offered by the selected college.");
        }

        if (!ModelState.IsValid)
        {
            model.FollowUps = await _patientService.GetFollowUpsAsync(model.PatientId);
            PopulateAcademicOptions(model.College);
            return View(model);
        }

        var result = await _patientService.UpdateAsync(model);
        if (!result.Succeeded)
        {
            if (result.ErrorMessage == DuplicateIdNumberMessage)
            {
                ModelState.AddModelError(nameof(model.IdNumber), DuplicateIdNumberMessage);
                model.FollowUps = await _patientService.GetFollowUpsAsync(model.PatientId);
                PopulateAcademicOptions(model.College);
                return View(model);
            }

            TempData["ErrorMessage"] = result.ErrorMessage ?? "The patient could not be updated.";
            return RedirectToAction(nameof(Index));
        }

        TempData["SuccessMessage"] = "Patient updated successfully.";
        await LogEntityAsync("Updated", "Patient", model.PatientId.ToString());

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Programs(string college)
    {
        return Json(CollegeProgramCatalog.GetPrograms(college));
    }

    private void PopulateAcademicOptions(string? selectedCollege = null)
    {
        ViewBag.Colleges = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            CollegeProgramCatalog.Colleges, "Code", "DisplayName", selectedCollege);
        ViewBag.Programs = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            CollegeProgramCatalog.GetPrograms(selectedCollege), "Code", "DisplayName");
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var patient = await _patientService.GetByIdAsync(id);
        if (patient is null)
        {
            TempData["ErrorMessage"] = "The requested patient could not be found.";
            return RedirectToAction(nameof(Index));
        }

        return View(new PatientDeleteViewModel
        {
            PatientId = patient.PatientId,
            FullName = GetFullName(patient),
            IdNumber = patient.IdNumber
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(PatientDeleteViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "The patient could not be deleted because the request was invalid.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var result = await _patientService.DeleteAsync(model.PatientId);
            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] = result.ErrorMessage ?? "The patient could not be deleted.";
                return RedirectToAction(nameof(Index));
            }
        }
        catch (DbUpdateException)
        {
            TempData["ErrorMessage"] =
                "This patient cannot be deleted because it has linked records.";
            return RedirectToAction(nameof(Index));
        }

        TempData["SuccessMessage"] = "Patient deleted successfully.";
        await LogEntityAsync("Deleted", "Patient", model.PatientId.ToString());
        return RedirectToAction(nameof(Index));
    }

    private static PatientFormViewModel ToFormViewModel(Patient patient)
    {
        return new PatientFormViewModel
        {
            PatientId = patient.PatientId,
            IdNumber = patient.IdNumber,
            FirstName = patient.FirstName,
            MiddleName = patient.MiddleName,
            LastName = patient.LastName,
            Sex = patient.Sex,
            DateOfBirth = patient.DateOfBirth,
            College = patient.College,
            Program = patient.Program,
            YearLevel = patient.YearLevel,
            ContactNo = patient.ContactNo,
            EmergencyContactName = patient.EmergencyContactName,
            EmergencyContactNo = patient.EmergencyContactNo
        };
    }

    private static string GetFullName(Patient patient)
    {
        return string.Join(' ', new[] { patient.FirstName, patient.MiddleName, patient.LastName }
            .Where(name => !string.IsNullOrWhiteSpace(name)));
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

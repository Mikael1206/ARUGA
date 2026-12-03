using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PupCms.Web.Models;
using PupCms.Web.Services;
using PupCms.Web.ViewModels;

namespace PupCms.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public sealed class FollowUpsController : Controller
{
    private readonly IFollowUpService _followUpService;

    public FollowUpsController(IFollowUpService followUpService)
    {
        _followUpService = followUpService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? searchText, string? filter)
    {
        var selectedFilter = NormalizeFilter(filter);
        return View(await _followUpService.GetAllAsync(searchText, selectedFilter));
    }

    [HttpGet]
    public async Task<IActionResult> Create(int visitId)
    {
        var model = await _followUpService.GetCreateModelAsync(visitId);
        if (model is null)
        {
            TempData["ErrorMessage"] = "The requested visit could not be found.";
            return RedirectToAction("Index", "Patients");
        }

        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(FollowUpCreateViewModel model)
    {
        if (model.ScheduledDate is not null && model.ScheduledDate.Value < DateTime.Now)
        {
            ModelState.AddModelError(nameof(model.ScheduledDate), "Choose a date that is today or later.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateFormContextAsync(model);
            if (string.IsNullOrEmpty(model.PatientName))
            {
                TempData["ErrorMessage"] = "The requested visit could not be found.";
                return RedirectToAction("Index", "Patients");
            }

            return View(model);
        }

        var result = await _followUpService.CreateAsync(model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "The follow-up could not be scheduled.");
            await PopulateFormContextAsync(model);
            if (string.IsNullOrEmpty(model.PatientName))
            {
                TempData["ErrorMessage"] = result.ErrorMessage ?? "The requested visit could not be found.";
                return RedirectToAction("Index", "Patients");
            }

            return View(model);
        }

        TempData["SuccessMessage"] = $"Follow-up scheduled for {model.ScheduledDate!.Value.ToString("MMM d, yyyy h:mm tt")}.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateFormContextAsync(FollowUpCreateViewModel model)
    {
        var context = await _followUpService.GetCreateModelAsync(model.VisitId);
        if (context is null)
        {
            model.PatientName = string.Empty;
            return;
        }

        model.PatientId = context.PatientId;
        model.PatientName = context.PatientName;
        model.VisitDate = context.VisitDate;
        model.Complaint = context.Complaint;
        model.Clinicians = context.Clinicians;
    }

    private static string NormalizeFilter(string? filter) =>
        filter is "Scheduled" or "Completed" or "Missed" or "Rescheduled" or "Cancelled"
            ? filter
            : "all";
}

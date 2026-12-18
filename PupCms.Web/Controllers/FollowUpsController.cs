using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PupCms.Web.Models;
using PupCms.Web.Models.Enums;
using PupCms.Web.Services;
using PupCms.Web.ViewModels;

namespace PupCms.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public sealed class FollowUpsController : Controller
{
    private readonly IFollowUpService _followUpService;
    private readonly IAuditService _auditService;

    public FollowUpsController(IFollowUpService followUpService, IAuditService auditService)
    {
        _followUpService = followUpService;
        _auditService = auditService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? searchText, string? filter)
    {
        var selectedFilter = NormalizeFilter(filter);
        return View(await _followUpService.GetAllAsync(searchText, selectedFilter, HttpContext.RequestAborted));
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
        await LogEntityAsync("Created", "FollowUp", result.FollowUpId?.ToString());
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(
        int followUpId,
        int visitId,
        string status,
        string? outcome,
        string? outcomeNotes,
        string? cancellationReason,
        DateTime? nextScheduledDate)
    {
        if (!Enum.TryParse<FollowUpStatus>(status, ignoreCase: false, out var parsedStatus)
            || !Enum.IsDefined(parsedStatus)
            || !Enum.TryParse<FollowUpOutcome>(outcome, ignoreCase: false, out var parsedOutcome)
            || !Enum.IsDefined(parsedOutcome))
        {
            TempData["ErrorMessage"] = "Choose a valid status and outcome.";
            return RedirectToAction("Details", "Visits", new { id = visitId });
        }

        var result = await _followUpService.UpdateStatusAsync(
            followUpId, parsedStatus, parsedOutcome, outcomeNotes, cancellationReason, nextScheduledDate);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded ? "Follow-up status updated." : result.ErrorMessage;
        if (result.Succeeded)
        {
            await LogEntityAsync(status, "FollowUp", result.FollowUpId?.ToString());
        }
        return RedirectToAction("Details", "Visits", new { id = visitId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reschedule(int followUpId, int visitId, DateTime scheduledDate)
    {
        var result = await _followUpService.RescheduleAsync(followUpId, scheduledDate);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Succeeded
            ? $"Follow-up rescheduled for {scheduledDate.ToString("MMM d, yyyy h:mm tt")}."
            : result.ErrorMessage;
        if (result.Succeeded)
        {
            await LogEntityAsync("Rescheduled", "FollowUp", result.FollowUpId?.ToString());
        }
        return RedirectToAction("Details", "Visits", new { id = visitId });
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
            or "Ongoing" or "due-today" or "next-seven-days"
            ? filter
            : "all";

    private async Task LogEntityAsync(string action, string entityName, string? entityId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrWhiteSpace(userId) && !string.IsNullOrWhiteSpace(entityId))
        {
            await _auditService.LogAsync(userId, action, entityName, entityId);
        }
    }
}

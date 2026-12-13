using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PupCms.Web.Services;
using PupCms.Web.ViewModels;

namespace PupCms.Web.Controllers;

[Authorize(Roles = "Admin")]
public sealed class CertificatesController : Controller
{
    private readonly ICertificateService _certificateService;
    private readonly IAuditService _auditService;

    public CertificatesController(ICertificateService certificateService, IAuditService auditService)
    {
        _certificateService = certificateService;
        _auditService = auditService;
    }

    [HttpGet]
    public async Task<IActionResult> Issue(int visitId)
    {
        var model = await _certificateService.GetIssueFormAsync(visitId);
        if (model is null)
        {
            TempData["ErrorMessage"] = "The requested visit could not be found.";
            return RedirectToAction("Index", "Patients");
        }

        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Issue(IssueCertificateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return await ReturnIssueViewAsync(model);
        }

        var issuedById = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(issuedById))
        {
            return Challenge();
        }

        var certificateId = await _certificateService.CreateAsync(model, issuedById, DateTime.Today);
        if (certificateId is null)
        {
            TempData["ErrorMessage"] = "The requested visit could not be found.";
            return RedirectToAction("Index", "Patients");
        }

        await LogEntityAsync("Issued", "MedicalCertificate", certificateId.Value.ToString());

        TempData["SuccessMessage"] = "Medical certificate issued successfully.";
        return RedirectToAction(nameof(Print), new { id = certificateId.Value });
    }

    [HttpGet]
    public async Task<IActionResult> Print(int id)
    {
        var model = await _certificateService.GetForPrintAsync(id);
        if (model is null)
        {
            TempData["ErrorMessage"] = "The requested certificate could not be found.";
            return RedirectToAction("Index", "Patients");
        }

        await LogEntityAsync("Viewed", "MedicalCertificate", id.ToString());
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> DownloadPdf(int id)
    {
        var model = await _certificateService.GetForPrintAsync(id);
        if (model is null)
        {
            TempData["ErrorMessage"] = "The requested certificate could not be found.";
            return RedirectToAction("Index", "Patients");
        }

        await LogEntityAsync("Downloaded", "MedicalCertificate", id.ToString());
        return File(
            CertificatePdfGenerator.Generate(model),
            "application/pdf",
            CertificatePdfGenerator.CreateFileName(model));
    }

    private async Task<IActionResult> ReturnIssueViewAsync(IssueCertificateViewModel model)
    {
        var visitContext = await _certificateService.GetIssueFormAsync(model.VisitId);
        if (visitContext is null)
        {
            TempData["ErrorMessage"] = "The requested visit could not be found.";
            return RedirectToAction("Index", "Patients");
        }

        visitContext.ExcusedFrom = model.ExcusedFrom;
        visitContext.ExcusedTo = model.ExcusedTo;
        visitContext.Remarks = model.Remarks;
        return View(nameof(Issue), visitContext);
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

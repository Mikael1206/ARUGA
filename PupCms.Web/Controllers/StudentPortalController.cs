using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PupCms.Web.Models;
using PupCms.Web.Services;
using PupCms.Web.ViewModels;

namespace PupCms.Web.Controllers;

[Authorize(Roles = AppRoles.Student)]
public sealed class StudentPortalController : Controller
{
    private readonly IFollowUpService _followUpService;
    private readonly ICertificateShareService _shareService;
    private readonly ICertificateService _certificateService;

    public StudentPortalController(
        IFollowUpService followUpService,
        ICertificateShareService shareService,
        ICertificateService certificateService)
    {
        _followUpService = followUpService;
        _shareService = shareService;
        _certificateService = certificateService;
    }

    [HttpGet]
    public async Task<IActionResult> FollowUps()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        return View(new StudentFollowUpsViewModel
        {
            FollowUps = await _followUpService.GetStudentFollowUpsAsync(userId)
        });
    }

    [HttpGet]
    public async Task<IActionResult> FollowUpDetails(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var model = await _followUpService.GetStudentFollowUpDetailsAsync(id, userId);
        return model is null ? NotFound() : View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Certificates()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        return View(new StudentCertificatesViewModel
        {
            Certificates = await _shareService.GetStudentCertificatesAsync(userId)
        });
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.Student)]
    public async Task<IActionResult> CertificateDetails(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var model = await _certificateService.GetStudentCertificateDetailsAsync(id, userId);
        return model is null ? NotFound() : View(model);
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.Student)]
    public async Task<IActionResult> DownloadCertificatePdf(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var model = await _certificateService.GetStudentCertificateDetailsAsync(id, userId);
        if (model is null)
        {
            return NotFound();
        }

        return File(
            CertificatePdfGenerator.Generate(model),
            "application/pdf",
            CertificatePdfGenerator.CreateFileName(model));
    }

    [HttpGet]
    public async Task<IActionResult> Share(int id, string? search)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var model = await _shareService.GetShareOptionsAsync(id, userId, search);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Share(ShareCertificateViewModel model)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Choose a certificate and an approved professor.";
            return RedirectToAction(nameof(Certificates));
        }

        var result = await _shareService.ShareAsync(model.CertificateId, model.ProfessorId, userId);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded ? "Certificate shared successfully." : result.ErrorMessage;
        return RedirectToAction(nameof(Share), new { id = model.CertificateId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revoke(RevokeCertificateShareViewModel model)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "The share request was invalid.";
            return RedirectToAction(nameof(Certificates));
        }

        var result = await _shareService.RevokeAsync(model.ShareId, userId);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded ? "Certificate share revoked." : result.ErrorMessage;
        return result.CertificateId is int certificateId
            ? RedirectToAction(nameof(Share), new { id = certificateId })
            : RedirectToAction(nameof(Certificates));
    }
}

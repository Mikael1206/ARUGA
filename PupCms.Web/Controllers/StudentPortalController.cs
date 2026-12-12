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
    private readonly ICertificateService _certificateService;

    public StudentPortalController(
        IFollowUpService followUpService,
        ICertificateService certificateService)
    {
        _followUpService = followUpService;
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
            Certificates = await _certificateService.GetStudentCertificatesAsync(userId)
        });
    }
}

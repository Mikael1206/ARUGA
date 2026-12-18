using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PupCms.Web.Models;
using PupCms.Web.Services;
using PupCms.Web.ViewModels;

namespace PupCms.Web.Controllers;

[Authorize(Roles = AppRoles.Professor)]
public sealed class ProfessorPortalController : Controller
{
    private readonly ICertificateShareService _shareService;

    public ProfessorPortalController(ICertificateShareService shareService)
    {
        _shareService = shareService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        return View(new ProfessorCertificatesViewModel
        {
            Search = search,
            Certificates = await _shareService.GetProfessorCertificatesAsync(userId, search)
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var model = await _shareService.GetProfessorCertificateAsync(id, userId);
        return model is null ? Forbid() : View(model);
    }
}

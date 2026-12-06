using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PupCms.Web.Models;
using PupCms.Web.Services;

namespace PupCms.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class HomeController : Controller
{
    private readonly IFollowUpService _followUpService;

    public HomeController(IFollowUpService followUpService)
    {
        _followUpService = followUpService;
    }

    public async Task<IActionResult> Index()
    {
        await _followUpService.UpdateElapsedStatusesAsync();
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}

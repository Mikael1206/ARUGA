using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PupCms.Web.Models;

namespace PupCms.Web.Controllers;

[Authorize(Roles = AppRoles.Student)]
public class StudentPortalController : Controller
{
    public IActionResult FollowUps() => View();

    public IActionResult Certificates() => View();
}

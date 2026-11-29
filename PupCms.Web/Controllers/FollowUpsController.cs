using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PupCms.Web.Models;

namespace PupCms.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class FollowUpsController : Controller
{
    public IActionResult Index() => View();
}

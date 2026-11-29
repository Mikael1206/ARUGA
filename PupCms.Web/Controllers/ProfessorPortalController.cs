using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PupCms.Web.Models;

namespace PupCms.Web.Controllers;

[Authorize(Roles = AppRoles.Professor)]
public class ProfessorPortalController : Controller
{
    public IActionResult Index() => View();
}

using Microsoft.AspNetCore.Mvc;
using PupCms.Web.Models;
using PupCms.Web.Services;
using PupCms.Web.ViewModels;

namespace PupCms.Web.ViewComponents;

public sealed class UserMenuViewComponent : ViewComponent
{
    private readonly INavigationService _navigationService;

    public UserMenuViewComponent(INavigationService navigationService)
    {
        _navigationService = navigationService;
    }

    public IViewComponentResult Invoke()
    {
        var role = _navigationService.GetRole(HttpContext.User);
        var fullName = HttpContext.User.Identity?.Name ?? string.Empty;
        // TODO: Use ApplicationUser.FullName when the user model is available.

        return View(new UserMenuViewModel
        {
            FullName = fullName,
            RoleLabel = _navigationService.GetRoleLabel(role),
            ShowDirectLogout = role == AppRoles.Student
        });
    }
}

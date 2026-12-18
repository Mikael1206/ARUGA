using Microsoft.AspNetCore.Mvc;
using PupCms.Web.Services;
using PupCms.Web.ViewModels;

namespace PupCms.Web.ViewComponents;

// Fixed bottom tab bar for the Student and Professor portals on phones
// (< 576px). Items come from NavigationService, the single source of
// truth, exactly like NavMenuViewComponent; the component is rendered
// from _Layout only for portal users and is hidden at >= 576px and in
// print through markup classes (d-sm-none, d-print-none).
public sealed class MobileTabBarViewComponent : ViewComponent
{
    private readonly INavigationService _navigationService;

    public MobileTabBarViewComponent(INavigationService navigationService)
    {
        _navigationService = navigationService;
    }

    public IViewComponentResult Invoke()
    {
        var role = _navigationService.GetRole(HttpContext.User);
        var items = _navigationService.GetMenuItems(role);
        var currentController = ViewContext.RouteData.Values["controller"]?.ToString();
        var currentAction = ViewContext.RouteData.Values["action"]?.ToString();

        var model = items.Select(item => new NavigationMenuItemViewModel
        {
            Text = item.Text,
            Controller = item.Controller,
            Action = item.Action,
            IsActive = string.Equals(item.Controller, currentController, StringComparison.OrdinalIgnoreCase)
                && (items.Count(candidate => string.Equals(candidate.Controller, item.Controller, StringComparison.OrdinalIgnoreCase)) == 1
                    || string.Equals(item.Action, currentAction, StringComparison.OrdinalIgnoreCase))
        });

        return View(model);
    }
}

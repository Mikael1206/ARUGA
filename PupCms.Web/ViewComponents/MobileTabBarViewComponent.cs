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
            IsActive = IsActive(item, items, currentController, currentAction)
        });

        return View(model);
    }

    // Section-level highlighting for the tab bar: detail and action
    // pages belong to their section tab (FollowUpDetails -> My
    // follow-ups; CertificateDetails/Share -> My certificates), which
    // matches the mobile frames where the section tile stays active.
    private static bool IsActive(
        NavigationMenuItem item,
        IReadOnlyList<NavigationMenuItem> items,
        string? currentController,
        string? currentAction)
    {
        if (!string.Equals(item.Controller, currentController, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (items.Count(candidate => string.Equals(candidate.Controller, item.Controller, StringComparison.OrdinalIgnoreCase)) == 1)
        {
            return true;
        }

        return item.Action switch
        {
            "FollowUps" => currentAction is "FollowUps" or "FollowUpDetails",
            "Certificates" => currentAction is "Certificates" or "CertificateDetails" or "Share",
            _ => string.Equals(item.Action, currentAction, StringComparison.OrdinalIgnoreCase)
        };
    }
}

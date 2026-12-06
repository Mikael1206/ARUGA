using Microsoft.AspNetCore.Mvc;
using PupCms.Web.Services;
using PupCms.Web.ViewModels;

namespace PupCms.Web.ViewComponents;

public sealed class NavMenuViewComponent : ViewComponent
{
    private readonly INavigationService _navigationService;

    public NavMenuViewComponent(INavigationService navigationService)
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

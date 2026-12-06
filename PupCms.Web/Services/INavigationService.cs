using System.Security.Claims;

namespace PupCms.Web.Services;

public interface INavigationService
{
    string? GetRole(ClaimsPrincipal user);
    IReadOnlyList<NavigationMenuItem> GetMenuItems(string? role);
    string GetRoleLabel(string? role);
}

using System.Security.Claims;
using PupCms.Web.Models;

namespace PupCms.Web.Services;

public sealed class NavigationService : INavigationService
{
    private static readonly NavigationMenuItem[] AdminMenuItems =
    [
        new("Dashboard", "Home", "Index"),
        new("Accounts", "Admin", "Accounts"),
        new("Admin Users", "Admin", "AdminUsers"),
        new("Patients", "Patients", "Index"),
        new("Visits", "Visits", "Index"),
        new("Medical Certificates", "Certificates", "Index"),
        new("Follow-ups", "FollowUps", "Index"),
        new("Medicines", "Medicines", "Index"),
        new("Reports", "Reports", "Index"),
        new("Audit Log", "Admin", "AuditLog")
    ];

    private static readonly NavigationMenuItem[] StudentMenuItems =
    [
        new("My follow-ups", "StudentPortal", "FollowUps"),
        new("My certificates", "StudentPortal", "Certificates")
    ];

    private static readonly NavigationMenuItem[] ProfessorMenuItems =
    [
        new("Shared certificates", "ProfessorPortal", "Index")
    ];

    public string? GetRole(ClaimsPrincipal user)
    {
        if (user.IsInRole(AppRoles.Admin))
        {
            return AppRoles.Admin;
        }

        if (user.IsInRole(AppRoles.Student))
        {
            return AppRoles.Student;
        }

        if (user.IsInRole(AppRoles.Professor))
        {
            return AppRoles.Professor;
        }

        return null;
    }

    public IReadOnlyList<NavigationMenuItem> GetMenuItems(string? role)
    {
        return role switch
        {
            AppRoles.Admin => AdminMenuItems,
            AppRoles.Student => StudentMenuItems,
            AppRoles.Professor => ProfessorMenuItems,
            _ => Array.Empty<NavigationMenuItem>()
        };
    }

    public string GetRoleLabel(string? role)
    {
        return role switch
        {
            AppRoles.Admin => "Clinic staff",
            AppRoles.Professor => "Professor",
            AppRoles.Student => "Student",
            _ => string.Empty
        };
    }
}

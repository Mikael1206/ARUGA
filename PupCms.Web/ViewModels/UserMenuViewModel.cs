namespace PupCms.Web.ViewModels;

public sealed class UserMenuViewModel
{
    public required string FullName { get; init; }
    public required string RoleLabel { get; init; }
    public bool ShowDirectLogout { get; init; }
}

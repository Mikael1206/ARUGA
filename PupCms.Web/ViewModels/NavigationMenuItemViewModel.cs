namespace PupCms.Web.ViewModels;

public sealed class NavigationMenuItemViewModel
{
    public required string Text { get; init; }
    public required string Controller { get; init; }
    public required string Action { get; init; }
    public bool IsActive { get; init; }
}

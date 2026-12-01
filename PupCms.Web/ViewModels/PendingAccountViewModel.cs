namespace PupCms.Web.ViewModels;

public sealed class PendingAccountViewModel
{
    public string Id { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;
    public string? StudentIdNumber { get; init; }
    public DateTime CreatedAt { get; init; }
}

namespace PupCms.Web.ViewModels;

public sealed class StudentFollowUpDetailsViewModel
{
    public int FollowUpId { get; init; }
    public DateTime ScheduledDate { get; init; }
    public string Status { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;
    public string Instructions { get; init; } = string.Empty;
}

namespace PupCms.Web.ViewModels;

public sealed class StudentFollowUpsViewModel
{
    public IReadOnlyList<StudentFollowUpListItemViewModel> FollowUps { get; init; } =
        Array.Empty<StudentFollowUpListItemViewModel>();
}

public sealed class StudentFollowUpListItemViewModel
{
    public int FollowUpId { get; init; }
    public DateTime ScheduledDate { get; init; }
    public string Status { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;
    public string Instructions { get; init; } = string.Empty;
}

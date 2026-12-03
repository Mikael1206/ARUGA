namespace PupCms.Web.ViewModels;

public sealed class FollowUpListViewModel
{
    public IReadOnlyList<FollowUpListItemViewModel> FollowUps { get; set; } = [];
    public string? SearchText { get; set; }
    public string SelectedFilter { get; set; } = "all";
}

public sealed class FollowUpListItemViewModel
{
    public int FollowUpId { get; set; }
    public int VisitId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string PatientIdNumber { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public DateTime ScheduledDate { get; set; }
    public string AssignedClinicianName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}

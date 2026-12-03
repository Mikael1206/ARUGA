namespace PupCms.Web.ViewModels;

public sealed class VisitListViewModel
{
    public int PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public IReadOnlyList<VisitListItemViewModel> Visits { get; set; } = [];
}

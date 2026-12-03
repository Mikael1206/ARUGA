namespace PupCms.Web.ViewModels;

public sealed class VisitListItemViewModel
{
    public int VisitId { get; set; }
    public DateTime VisitDate { get; set; }
    public string Complaint { get; set; } = string.Empty;
    public decimal Temperature { get; set; }
    public string BloodPressure { get; set; } = string.Empty;
    public int PulseRate { get; set; }
    public string Assessment { get; set; } = string.Empty;
}

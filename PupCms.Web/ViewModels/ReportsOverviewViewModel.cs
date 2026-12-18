namespace PupCms.Web.ViewModels;

public sealed class ReportsOverviewViewModel
{
    public ReportFilterViewModel Filter { get; set; } = new();
    public FollowUpCompletionRateViewModel CompletionRate { get; set; } = new();
    public MissedFollowUpReportViewModel MissedFollowUps { get; set; } = new();
    public VisitsPerCollegeReportViewModel VisitsPerCollege { get; set; } = new();
    public TopComplaintsReportViewModel TopComplaints { get; set; } = new();
}

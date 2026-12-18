using PupCms.Web.ViewModels;

namespace PupCms.Web.Services;

public interface IReportService
{
    Task<FollowUpCompletionRateViewModel> GetCompletionRateAsync(
        ReportFilterViewModel filter,
        CancellationToken cancellationToken = default);

    Task<MissedFollowUpReportViewModel> GetMissedFollowUpsAsync(
        ReportFilterViewModel filter,
        CancellationToken cancellationToken = default);

    Task<VisitsPerCollegeReportViewModel> GetVisitsPerCollegeAsync(
        ReportFilterViewModel filter,
        CancellationToken cancellationToken = default);

    Task<TopComplaintsReportViewModel> GetTopComplaintsAsync(
        ReportFilterViewModel filter,
        CancellationToken cancellationToken = default);
}

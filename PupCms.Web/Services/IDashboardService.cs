using PupCms.Web.ViewModels;

namespace PupCms.Web.Services;

public interface IDashboardService
{
    Task<DashboardViewModel> GetDashboardAsync(CancellationToken cancellationToken = default);
}

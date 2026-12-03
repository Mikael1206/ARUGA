using PupCms.Web.ViewModels;

namespace PupCms.Web.Services;

public sealed record FollowUpOperationResult(bool Succeeded, string? ErrorMessage = null);

public interface IFollowUpService
{
    Task<FollowUpCreateViewModel?> GetCreateModelAsync(int visitId);
    Task<FollowUpListViewModel> GetAllAsync(string? searchText = null, string? filter = null);
    Task<FollowUpOperationResult> CreateAsync(FollowUpCreateViewModel model);
}

using PupCms.Web.ViewModels;
using PupCms.Web.Models.Enums;

namespace PupCms.Web.Services;

public sealed record FollowUpOperationResult(
    bool Succeeded,
    string? ErrorMessage = null,
    int? FollowUpId = null);

public interface IFollowUpService
{
    Task<FollowUpCreateViewModel?> GetCreateModelAsync(int visitId);
    Task UpdateElapsedStatusesAsync(CancellationToken cancellationToken = default);
    Task<FollowUpListViewModel> GetAllAsync(
        string? searchText = null,
        string? filter = null,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StudentFollowUpListItemViewModel>> GetStudentFollowUpsAsync(string userId);
    Task<StudentFollowUpDetailsViewModel?> GetStudentFollowUpDetailsAsync(int followUpId, string userId);
    Task<FollowUpOperationResult> CreateAsync(FollowUpCreateViewModel model);
    Task<FollowUpOperationResult> UpdateStatusAsync(
        int followUpId,
        FollowUpStatus status,
        FollowUpOutcome outcome,
        string? outcomeNotes,
        string? cancellationReason,
        DateTime? nextScheduledDate);
    Task<FollowUpOperationResult> RescheduleAsync(int followUpId, DateTime scheduledDate);
}

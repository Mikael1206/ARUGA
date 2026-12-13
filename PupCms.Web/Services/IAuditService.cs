using PupCms.Web.ViewModels;

namespace PupCms.Web.Services;

public interface IAuditService
{
    Task LogAsync(string userId, string action, string entityName, string entityId);
    Task<IReadOnlyList<AuditLogItemViewModel>> GetAsync(
        string? userId,
        DateTime? from,
        DateTime? to);
    Task<IReadOnlyList<AuditUserFilterViewModel>> GetUsersAsync();
}

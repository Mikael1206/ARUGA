namespace PupCms.Web.Services;

public interface IAuditService
{
    Task LogAsync(string userId, string action, string entityName, string entityId);
}

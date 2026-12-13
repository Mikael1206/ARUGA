namespace PupCms.Web.ViewModels;

public sealed class AuditLogItemViewModel
{
    public int AuditLogId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}

public sealed class AuditUserFilterViewModel
{
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
}

public sealed class AuditLogListViewModel
{
    public string? UserId { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public IReadOnlyList<AuditUserFilterViewModel> Users { get; set; } = [];
    public IReadOnlyList<AuditLogItemViewModel> Items { get; set; } = [];
}

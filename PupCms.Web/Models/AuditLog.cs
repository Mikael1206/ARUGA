using System.ComponentModel.DataAnnotations;

namespace PupCms.Web.Models;

public class AuditLog
{
    public int AuditLogId { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    [Required]
    [StringLength(100)]
    public string Action { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string EntityName { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string EntityId { get; set; } = string.Empty;

    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

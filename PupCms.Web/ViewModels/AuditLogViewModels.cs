using System.ComponentModel.DataAnnotations;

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

public sealed class AuditLogListViewModel : IValidatableObject
{
    public string? UserId { get; set; }
    [System.ComponentModel.DataAnnotations.DisplayFormat(DataFormatString = "{0:MM/dd/yyyy}", ApplyFormatInEditMode = true)]
    public DateTime? From { get; set; }
    [System.ComponentModel.DataAnnotations.DisplayFormat(DataFormatString = "{0:MM/dd/yyyy}", ApplyFormatInEditMode = true)]
    public DateTime? To { get; set; }
    public IReadOnlyList<AuditUserFilterViewModel> Users { get; set; } = [];
    public IReadOnlyList<AuditLogItemViewModel> Items { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var today = DateTime.Today;
        if (From.HasValue && From.Value.Date > today)
        {
            yield return new ValidationResult("The From date cannot be in the future.", [nameof(From)]);
        }

        if (To.HasValue && To.Value.Date > today)
        {
            yield return new ValidationResult("The To date cannot be in the future.", [nameof(To)]);
        }

        if (From.HasValue && To.HasValue && From.Value.Date > To.Value.Date)
        {
            yield return new ValidationResult(
                "The From date must be on or before the To date.",
                [nameof(From), nameof(To)]);
        }
    }
}

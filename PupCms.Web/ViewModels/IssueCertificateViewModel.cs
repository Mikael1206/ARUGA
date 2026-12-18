using System.ComponentModel.DataAnnotations;

namespace PupCms.Web.ViewModels;

public sealed class IssueCertificateViewModel : IValidatableObject
{
    public int VisitId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string IdNumber { get; set; } = string.Empty;
    public string College { get; set; } = string.Empty;
    public string Program { get; set; } = string.Empty;

    [Required(ErrorMessage = "The excused-from date is required.")]
    [DataType(DataType.Date)]
    public DateTime? ExcusedFrom { get; set; }

    [Required(ErrorMessage = "The excused-to date is required.")]
    [DataType(DataType.Date)]
    public DateTime? ExcusedTo { get; set; }

    [StringLength(2000)]
    public string? Remarks { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var timeProvider = validationContext.GetService(typeof(TimeProvider)) as TimeProvider
            ?? TimeProvider.System;
        var today = timeProvider.GetLocalNow().Date;

        if (ExcusedFrom.HasValue && ExcusedFrom.Value.Date < today)
        {
            yield return new ValidationResult(
                "Excused dates cannot be earlier than today.",
                [nameof(ExcusedFrom)]);
        }

        if (ExcusedTo.HasValue && ExcusedTo.Value.Date < today)
        {
            yield return new ValidationResult(
                "Excused dates cannot be earlier than today.",
                [nameof(ExcusedTo)]);
        }

        if (ExcusedFrom.HasValue
            && ExcusedTo.HasValue
            && ExcusedTo.Value.Date < ExcusedFrom.Value.Date)
        {
            yield return new ValidationResult(
                "The excused-to date cannot be before the excused-from date.",
                [nameof(ExcusedTo)]);
        }
    }
}

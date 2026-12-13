using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace PupCms.Web.ViewModels;

public sealed class ReportFilterViewModel : IValidatableObject
{
    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:MM/dd/yyyy}", ApplyFormatInEditMode = true)]
    public DateTime? From { get; set; }

    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:MM/dd/yyyy}", ApplyFormatInEditMode = true)]
    public DateTime? To { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var today = DateTime.Today;
        if (From.HasValue && From.Value.Date > today)
        {
            yield return new ValidationResult(
                "The From date cannot be in the future.",
                [nameof(From)]);
        }

        if (To.HasValue && To.Value.Date > today)
        {
            yield return new ValidationResult(
                "The To date cannot be in the future.",
                [nameof(To)]);
        }

        if (From.HasValue && To.HasValue && From.Value.Date > To.Value.Date)
        {
            yield return new ValidationResult(
                "The From date must be on or before the To date.",
                [nameof(From), nameof(To)]);
        }
    }

    public DateTime StartDate => DateTime.SpecifyKind((From ?? DateTime.MinValue).Date, DateTimeKind.Unspecified);
    public DateTime EndDateExclusive => DateTime.SpecifyKind((To ?? DateTime.Today).Date.AddDays(1), DateTimeKind.Unspecified);
    public string PeriodLabel
    {
        get
        {
            var from = From?.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture);
            var to = To?.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture);
            if (from is null && to is null) return $"All dates through {DateTime.Today.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture)}";
            if (from is null) return $"Through {to}";
            if (to is null) return $"From {from}";
            return $"{from} - {to}";
        }
    }
}

public sealed class FollowUpStatusCountViewModel
{
    public string Status { get; set; } = string.Empty;
    public int Count { get; set; }
}

public sealed class FollowUpCompletionRateViewModel
{
    public ReportFilterViewModel Filter { get; set; } = new();
    public IReadOnlyList<FollowUpStatusCountViewModel> StatusCounts { get; set; } = [];
    public int EligibleCount { get; set; }
    public int CompletedCount { get; set; }
    public decimal CompletionPercentage { get; set; }
}

public sealed class MissedFollowUpReportItemViewModel
{
    public string PatientName { get; set; } = string.Empty;
    public string IdNumber { get; set; } = string.Empty;
    public DateTime ScheduledDate { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string AssignedClinicianName { get; set; } = string.Empty;
}

public sealed class MissedFollowUpReportViewModel
{
    public ReportFilterViewModel Filter { get; set; } = new();
    public IReadOnlyList<MissedFollowUpReportItemViewModel> Items { get; set; } = [];
}

public sealed class CollegeVisitCountViewModel
{
    public string College { get; set; } = string.Empty;
    public int VisitCount { get; set; }
}

public sealed class VisitsPerCollegeReportViewModel
{
    public ReportFilterViewModel Filter { get; set; } = new();
    public IReadOnlyList<CollegeVisitCountViewModel> Items { get; set; } = [];
}

public sealed class ComplaintCountViewModel
{
    public string Complaint { get; set; } = string.Empty;
    public int Count { get; set; }
}

public sealed class TopComplaintsReportViewModel
{
    public ReportFilterViewModel Filter { get; set; } = new();
    public IReadOnlyList<ComplaintCountViewModel> Items { get; set; } = [];
}

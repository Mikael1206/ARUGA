using System.ComponentModel.DataAnnotations;

namespace PupCms.Web.ViewModels;

public sealed class ReportFilterViewModel : IValidatableObject
{
    [Required]
    [DataType(DataType.Date)]
    public DateTime? From { get; set; }

    [Required]
    [DataType(DataType.Date)]
    public DateTime? To { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (From.HasValue && To.HasValue && From.Value.Date > To.Value.Date)
        {
            yield return new ValidationResult(
                "The From date must be on or before the To date.",
                [nameof(From), nameof(To)]);
        }
    }

    public void ApplyDefaultRange()
    {
        if (!From.HasValue)
        {
            From = DateTime.Today.AddDays(-29);
        }
        if (!To.HasValue)
        {
            To = DateTime.Today;
        }
    }

    public DateTime StartDate => (From ?? DateTime.Today.AddDays(-29)).Date;
    public DateTime EndDateExclusive => (To ?? DateTime.Today).Date.AddDays(1);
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

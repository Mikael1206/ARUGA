namespace PupCms.Web.ViewModels;

public sealed class VisitDetailsViewModel
{
    public int VisitId { get; set; }
    public int PatientId { get; set; }
    public string? PatientName { get; set; } = string.Empty;
    public string ClinicianName { get; set; } = string.Empty;
    public DateTime VisitDate { get; set; }
    public string Complaint { get; set; } = string.Empty;
    public decimal Temperature { get; set; }
    public string BloodPressure { get; set; } = string.Empty;
    public int PulseRate { get; set; }
    public string Assessment { get; set; } = string.Empty;
    public string ActionTaken { get; set; } = string.Empty;
    public IReadOnlyList<VisitFollowUpViewModel> FollowUps { get; set; } = [];
}

public sealed class VisitFollowUpViewModel
{
    public int FollowUpId { get; set; }
    public DateTime ScheduledDate { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Outcome { get; set; } = string.Empty;
    public string? OutcomeNotes { get; set; }
    public string? CancellationReason { get; set; }
    public int? PreviousFollowUpId { get; set; }
}

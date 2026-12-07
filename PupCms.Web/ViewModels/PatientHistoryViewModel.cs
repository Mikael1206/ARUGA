using PupCms.Web.Models.Enums;

namespace PupCms.Web.ViewModels;

public sealed class PatientHistoryViewModel
{
    public int PatientId { get; set; }
    public string IdNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Sex { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string College { get; set; } = string.Empty;
    public string Program { get; set; } = string.Empty;
    public int YearLevel { get; set; }
    public string ContactNo { get; set; } = string.Empty;
    public List<VisitHistoryItem> Visits { get; set; } = [];
    public List<FollowUpHistoryItem> FollowUps { get; set; } = [];
    public List<CertificateHistoryItem> Certificates { get; set; } = [];
}

public sealed class VisitHistoryItem
{
    public int VisitId { get; set; }
    public DateTime VisitDate { get; set; }
    public string Complaint { get; set; } = string.Empty;
    public decimal Temperature { get; set; }
    public string BloodPressure { get; set; } = string.Empty;
    public int PulseRate { get; set; }
    public string Assessment { get; set; } = string.Empty;
    public string ActionTaken { get; set; } = string.Empty;
}

public sealed class FollowUpHistoryItem
{
    public int FollowUpId { get; set; }
    public int VisitId { get; set; }
    public DateTime VisitDate { get; set; }
    public DateTime ScheduledDate { get; set; }
    public string Reason { get; set; } = string.Empty;
    public FollowUpStatus Status { get; set; }
    public FollowUpOutcome Outcome { get; set; }
    public int? PreviousFollowUpId { get; set; }
    public DateTime? PreviousFollowUpScheduledDate { get; set; }
}

public sealed class CertificateHistoryItem
{
    public int CertificateId { get; set; }
    public string ReferenceNo { get; set; } = string.Empty;
    public DateTime IssuedDate { get; set; }
    public DateTime ExcusedFrom { get; set; }
    public DateTime ExcusedTo { get; set; }
}

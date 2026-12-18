using System.ComponentModel.DataAnnotations;
using PupCms.Web.Models.Enums;

namespace PupCms.Web.Models;

public class FollowUp
{
    public int FollowUpId { get; set; }

    public int VisitId { get; set; }
    public Visit Visit { get; set; } = null!;

    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    [Required]
    public string AssignedClinicianId { get; set; } = string.Empty;
    public ApplicationUser AssignedClinician { get; set; } = null!;

    public DateTime ScheduledDate { get; set; }

    [Required]
    [StringLength(1000)]
    public string Reason { get; set; } = string.Empty;

    [Required]
    [StringLength(2000)]
    public string Instructions { get; set; } = string.Empty;

    public FollowUpStatus Status { get; set; } = FollowUpStatus.Scheduled;
    public FollowUpOutcome Outcome { get; set; } = FollowUpOutcome.NotSet;

    [StringLength(2000)]
    public string? OutcomeNotes { get; set; }

    [StringLength(1000)]
    public string? CancellationReason { get; set; }

    public DateTime? CompletedAt { get; set; }

    public int? PreviousFollowUpId { get; set; }
    public FollowUp? PreviousFollowUp { get; set; }
    public ICollection<FollowUp> RescheduledFollowUps { get; set; } = new List<FollowUp>();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

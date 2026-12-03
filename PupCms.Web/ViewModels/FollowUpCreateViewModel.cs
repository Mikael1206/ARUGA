using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace PupCms.Web.ViewModels;

public sealed class FollowUpCreateViewModel
{
    public int VisitId { get; set; }
    public int PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public DateTime VisitDate { get; set; }
    public string Complaint { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter Follow-up date and time.")]
    [DataType(DataType.DateTime)]
    [Display(Name = "Follow-up date and time")]
    public DateTime? ScheduledDate { get; set; }

    [Required(ErrorMessage = "Please enter Reason.")]
    [StringLength(1000)]
    [Display(Name = "Reason")]
    public string Reason { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter Instructions for the patient.")]
    [StringLength(2000)]
    [Display(Name = "Instructions for the patient")]
    public string Instructions { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please choose Assigned clinician.")]
    [Display(Name = "Assigned clinician")]
    public string AssignedClinicianId { get; set; } = string.Empty;

    public IReadOnlyList<SelectListItem> Clinicians { get; set; } = [];
}

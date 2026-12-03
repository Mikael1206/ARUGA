using System.ComponentModel.DataAnnotations;

namespace PupCms.Web.ViewModels;

public sealed class VisitDeleteViewModel
{
    [Range(1, int.MaxValue)]
    public int VisitId { get; set; }

    public string PatientName { get; set; } = string.Empty;
    public DateTime VisitDate { get; set; }
    public string Complaint { get; set; } = string.Empty;
}

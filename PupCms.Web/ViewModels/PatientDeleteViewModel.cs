using System.ComponentModel.DataAnnotations;

namespace PupCms.Web.ViewModels;

public sealed class PatientDeleteViewModel
{
    [Range(1, int.MaxValue)]
    public int PatientId { get; set; }

    public string FullName { get; set; } = string.Empty;
    public string IdNumber { get; set; } = string.Empty;
}

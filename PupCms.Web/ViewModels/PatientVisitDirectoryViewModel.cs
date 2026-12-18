using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace PupCms.Web.ViewModels;

public sealed class PatientVisitDirectoryViewModel
{
    public string? SearchTerm { get; set; }
    public string? College { get; set; }
    public int? YearLevel { get; set; }
    public int TotalPatients { get; set; }
    public IReadOnlyList<SelectListItem> Colleges { get; set; } = [];
    public IReadOnlyList<SelectListItem> YearLevels { get; set; } = [];
    public IReadOnlyList<PatientVisitDirectoryRowViewModel> Patients { get; set; } = [];
}

public sealed class PatientVisitDirectoryRowViewModel
{
    public int PatientId { get; set; }
    public string IdNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string College { get; set; } = string.Empty;
    public string Program { get; set; } = string.Empty;
    public int YearLevel { get; set; }
    public DateTime LastVisitDate { get; set; }
    public string LastVisitDateText => LastVisitDate.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);
}

using PupCms.Web.Models;

namespace PupCms.Web.ViewModels;

public sealed class PatientListViewModel
{
    public string? SearchTerm { get; set; }
    public IReadOnlyList<Patient> Patients { get; set; } = [];
}

using System.ComponentModel.DataAnnotations;

namespace PupCms.Web.ViewModels;

public sealed class VisitEditViewModel : VisitFormViewModel
{
    [Range(1, int.MaxValue)]
    public int VisitId { get; set; }
}

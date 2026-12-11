using System.ComponentModel.DataAnnotations;

namespace PupCms.Web.ViewModels;

public sealed class DispensedMedicineViewModel
{
    [Display(Name = "Medicine")]
    public int? MedicineId { get; set; }

    [Display(Name = "Quantity")]
    public int? Quantity { get; set; }
}

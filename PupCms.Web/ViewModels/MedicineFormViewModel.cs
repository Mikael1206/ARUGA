using System.ComponentModel.DataAnnotations;
using PupCms.Web.Messages;

namespace PupCms.Web.ViewModels;

public sealed class MedicineFormViewModel
{
    public int MedicineId { get; set; }

    [Required(ErrorMessage = MedicineMessages.Required)]
    [StringLength(150)]
    [Display(Name = "Name")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = MedicineMessages.Required)]
    [StringLength(50)]
    [Display(Name = "Unit")]
    public string Unit { get; set; } = string.Empty;

    [Required(ErrorMessage = MedicineMessages.Required)]
    [Range(0, 100000, ErrorMessage = MedicineMessages.OutOfRange)]
    [Display(Name = "Stock quantity")]
    public int? StockQuantity { get; set; }

    [Required(ErrorMessage = MedicineMessages.Required)]
    [Range(0, 100000, ErrorMessage = MedicineMessages.OutOfRange)]
    [Display(Name = "Reorder level")]
    public int? ReorderLevel { get; set; }

    [Required(ErrorMessage = MedicineMessages.Required)]
    [DataType(DataType.Date)]
    [Display(Name = "Expiry date")]
    public DateTime? ExpiryDate { get; set; }
}

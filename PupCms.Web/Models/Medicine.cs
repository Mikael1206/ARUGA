using System.ComponentModel.DataAnnotations;

namespace PupCms.Web.Models;

public class Medicine
{
    public int MedicineId { get; set; }

    [Required]
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string Unit { get; set; } = string.Empty;

    [Range(0, int.MaxValue)]
    public int StockQuantity { get; set; }

    [Range(0, int.MaxValue)]
    public int ReorderLevel { get; set; }

    [DataType(DataType.Date)]
    public DateTime ExpiryDate { get; set; }

    public ICollection<MedicineDispensed> Dispensings { get; set; } = new List<MedicineDispensed>();
}

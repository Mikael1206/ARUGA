using System.ComponentModel.DataAnnotations;

namespace PupCms.Web.Models;

public class MedicineDispensed
{
    public int DispensedId { get; set; }

    public int VisitId { get; set; }
    public Visit Visit { get; set; } = null!;

    public int MedicineId { get; set; }
    public Medicine Medicine { get; set; } = null!;

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }
}

namespace PupCms.Web.ViewModels;

public sealed class MedicineAlertsViewModel
{
    public IReadOnlyList<MedicineListItemViewModel> LowStock { get; set; } = [];
    public IReadOnlyList<MedicineListItemViewModel> ExpiringSoon { get; set; } = [];
}

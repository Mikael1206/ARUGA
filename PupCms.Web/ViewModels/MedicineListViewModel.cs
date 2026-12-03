namespace PupCms.Web.ViewModels;

public sealed class MedicineListViewModel
{
    public IReadOnlyList<MedicineListItemViewModel> Items { get; set; } = [];
    public string? SearchText { get; set; }
    public string SelectedFilter { get; set; } = "all";
    public bool HasAnyMedicines { get; set; }
}

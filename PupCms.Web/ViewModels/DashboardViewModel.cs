namespace PupCms.Web.ViewModels;

public sealed class DashboardViewModel
{
    public DateTime Today { get; set; }
    public int DueTodayCount { get; set; }
    public int NextSevenDaysCount { get; set; }
    public int OverdueCount { get; set; }
    public int LowStockCount { get; set; }
    public int PendingApprovalsCount { get; set; }
    public IReadOnlyList<DashboardFollowUpItemViewModel> UpcomingFollowUps { get; set; } = [];
    public IReadOnlyList<DashboardFollowUpItemViewModel> DueTodayFollowUps { get; set; } = [];
    public IReadOnlyList<DashboardMedicineItemViewModel> LowStockMedicines { get; set; } = [];
}

public sealed class DashboardFollowUpItemViewModel
{
    public int FollowUpId { get; set; }
    public int VisitId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public DateTime ScheduledDate { get; set; }
    public string AssignedClinicianName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}

public sealed class DashboardMedicineItemViewModel
{
    public string Name { get; set; } = string.Empty;
    public int StockQuantity { get; set; }
    public string Unit { get; set; } = string.Empty;
    public int ReorderLevel { get; set; }
}

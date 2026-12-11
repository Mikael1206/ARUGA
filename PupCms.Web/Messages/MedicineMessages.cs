using System.Globalization;

namespace PupCms.Web.Messages;

public static class MedicineMessages
{
    public const string Required = "Please enter {0}.";
    public const string OutOfRange = "{0} must be between {1} and {2}.";
    public const string WholeNumber = "{0} must be a whole number between 0 and 100000.";
    public const string ValidDate = "Expiry date must be a valid date.";
    public const string ExpiryDateMustBeTodayOrLater = "Choose a date that is today or later.";
    public const string SearchPlaceholder = "Search medicines";
    public const string EmptyList = "No medicines yet. Add the first medicine to start tracking stock.";
    public const string NoResults = "No results for {0}. Try a different name or ID number.";
    public const string DeleteDialogTitle = "Delete this medicine?";
    public const string DeleteDialogBody = "This cannot be undone.";
    public const string CannotDeleteDispensed =
        "{0} cannot be deleted because it was given in a visit.";
    public const string NotFound = "The requested medicine could not be found.";
    public const string CreateFailed = "The medicine could not be added.";
    public const string UpdateFailed = "The medicine could not be updated.";
    public const string DeleteFailed = "The medicine could not be deleted.";
    public const string SavedChanges = "Changes saved.";
    public const string AlertsPageTitle = "Medicine alerts";
    public const string LowStockHeading = "Low stock";
    public const string ExpiringSoonHeading = "Expiring soon";
    public const string AllMedicinesWellStocked = "All medicines are well stocked.";
    public const string NoMedicinesExpiringSoon = "No medicines are expiring soon.";
    public const string ViewAlerts = "View alerts";

    public static string MedicineAdded(string name) => $"Saved. {name} was added.";

    public static string MedicineDeleted(string name) => $"{name} was deleted.";

    public static string LowStockAlert(string name, int stockQuantity, string unit, int reorderLevel) =>
        $"{name}: {stockQuantity} {unit} left. Restock at {reorderLevel}.";

    public static string ExpiryAlert(string name, DateTime expiryDate) =>
        $"{name} expires on {FormatDate(expiryDate)}.";

    public static string FormatDate(DateTime date) =>
        date.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);
}

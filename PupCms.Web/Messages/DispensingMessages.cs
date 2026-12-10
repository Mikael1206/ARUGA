namespace PupCms.Web.Messages;

public static class DispensingMessages
{
    public const string ChooseMedicine = "Please choose Medicine.";
    public const string EnterQuantity = "Please enter Quantity.";
    public const string PositiveQuantity = "Enter a number greater than 0.";
    public const string VisitNotFound = "The visit could not be found.";
    public const string SaveFailed = "The visit could not be saved.";

    public static string InsufficientStock(int quantity, string unit, string medicineName) =>
        $"Only {quantity} {unit} of {medicineName} left in stock.";

    public static string ExpiredMedicine(string medicineName) =>
        $"{medicineName} is expired and cannot be given.";

    public static string VisitSaved(string patientName) =>
        $"Visit saved for {patientName}.";
}

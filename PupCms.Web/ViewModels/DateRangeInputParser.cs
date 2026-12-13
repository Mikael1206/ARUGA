using System.Globalization;

namespace PupCms.Web.ViewModels;

public static class DateRangeInputParser
{
    private static readonly string[] AcceptedFormats = ["MM/dd/yyyy", "yyyy-MM-dd"];

    public static bool TryParse(string? value, out DateTime? date)
    {
        date = null;
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        if (!DateTime.TryParseExact(
                value.Trim(),
                AcceptedFormats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsed))
        {
            return false;
        }

        date = DateTime.SpecifyKind(parsed.Date, DateTimeKind.Unspecified);
        return true;
    }
}

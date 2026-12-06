using System.Text.RegularExpressions;

namespace PupCms.Web.Models;

public static partial class StudentIdNumberRules
{
    [GeneratedRegex(@"^(?<year>\d{4})-\d{5}-MN-0$", RegexOptions.CultureInvariant)]
    private static partial Regex FormatRegex();

    public static bool IsValid(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var match = FormatRegex().Match(value);
        return match.Success
            && int.TryParse(match.Groups["year"].Value, out var year)
            && year > 0
            && year <= DateTime.Today.Year;
    }
}

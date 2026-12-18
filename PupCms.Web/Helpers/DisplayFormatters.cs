using System.Globalization;
using PupCms.Web.Models.Enums;

namespace PupCms.Web.Helpers;

public static class DisplayFormatters
{
    public static string FormatDate(DateTime date) =>
        date.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);

public static string FormatDateTime(DateTime date) =>
        date.ToString("MMM d, yyyy h:mm tt", CultureInfo.InvariantCulture);

    public static string FormatOutcome(FollowUpOutcome outcome) =>
        outcome switch
        {
            FollowUpOutcome.NotSet => "-",
            FollowUpOutcome.Recovered => "Recovered",
            FollowUpOutcome.NeedsAnotherFollowUp => "Needs another follow-up",
            _ => "-"
        };
}

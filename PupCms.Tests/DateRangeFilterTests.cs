using System.ComponentModel.DataAnnotations;
using PupCms.Web.ViewModels;

namespace PupCms.Tests;

public sealed class DateRangeFilterTests
{
    [Theory]
    [InlineData("12/13/2026", true)]
    [InlineData("2026-12-13", true)]
    [InlineData("13/12/2026", false)]
    [InlineData("02/30/2026", false)]
    [InlineData("12-13-2026", false)]
    public void DateRangeInputParser_OnlyAcceptsUnambiguousSupportedDates(string input, bool expected)
    {
        var parsed = DateRangeInputParser.TryParse(input, out var date);

        Assert.Equal(expected, parsed);
        Assert.Equal(expected, date.HasValue);
    }

    [Fact]
    public void ReportFilter_RejectsFutureDates()
    {
        var filter = new ReportFilterViewModel
        {
            From = DateTime.Today.AddDays(1),
            To = DateTime.Today.AddDays(2)
        };

        var errors = Validate(filter);

        Assert.Contains(errors, error => error.ErrorMessage == "The From date cannot be in the future.");
        Assert.Contains(errors, error => error.ErrorMessage == "The To date cannot be in the future.");
    }

    [Fact]
    public void ReportFilter_RejectsFromDateAfterToDate()
    {
        var filter = new ReportFilterViewModel
        {
            From = DateTime.Today,
            To = DateTime.Today.AddDays(-1)
        };

        var errors = Validate(filter);

        Assert.Contains(errors, error => error.ErrorMessage == "The From date must be on or before the To date.");
    }

    [Fact]
    public void AuditLogFilter_RejectsFutureAndReversedDates()
    {
        var filter = new AuditLogListViewModel
        {
            From = DateTime.Today.AddDays(1),
            To = DateTime.Today
        };

        var errors = Validate(filter);

        Assert.Contains(errors, error => error.ErrorMessage == "The From date cannot be in the future.");
        Assert.Contains(errors, error => error.ErrorMessage == "The From date must be on or before the To date.");
    }

    private static List<ValidationResult> Validate(IValidatableObject model) =>
        model.Validate(new ValidationContext(model)).ToList();
}

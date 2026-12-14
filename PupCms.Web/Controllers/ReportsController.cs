using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using PupCms.Web.Models;
using PupCms.Web.Services;
using PupCms.Web.ViewModels;

namespace PupCms.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public sealed class ReportsController : Controller
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? from, string? to)
    {
        var filter = CreateFilter(from, to);
        var valid = TryValidateFilter(filter);

        var model = new ReportsOverviewViewModel { Filter = filter };
        if (!valid)
        {
            return View(model);
        }

        model.CompletionRate = await _reportService.GetCompletionRateAsync(filter);
        model.MissedFollowUps = await _reportService.GetMissedFollowUpsAsync(filter);
        model.VisitsPerCollege = await _reportService.GetVisitsPerCollegeAsync(filter);
        model.TopComplaints = await _reportService.GetTopComplaintsAsync(filter);

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> CompletionRate(string? from, string? to)
    {
        var filter = CreateFilter(from, to);
        if (!TryValidateFilter(filter))
        {
            return View(new FollowUpCompletionRateViewModel { Filter = filter });
        }

        var model = await _reportService.GetCompletionRateAsync(filter);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> MissedFollowUps(string? from, string? to)
    {
        var filter = CreateFilter(from, to);
        if (!TryValidateFilter(filter))
        {
            return View(new MissedFollowUpReportViewModel { Filter = filter });
        }

        var model = await _reportService.GetMissedFollowUpsAsync(filter);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> VisitsPerCollege(string? from, string? to)
    {
        var filter = CreateFilter(from, to);
        if (!TryValidateFilter(filter))
        {
            return View(new VisitsPerCollegeReportViewModel { Filter = filter });
        }

        var model = await _reportService.GetVisitsPerCollegeAsync(filter);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> TopComplaints(string? from, string? to)
    {
        var filter = CreateFilter(from, to);
        if (!TryValidateFilter(filter))
        {
            return View(new TopComplaintsReportViewModel { Filter = filter });
        }

        var model = await _reportService.GetTopComplaintsAsync(filter);
        return View(model);
    }

    private ReportFilterViewModel CreateFilter(string? from, string? to)
    {
        var fromIsValid = DateRangeInputParser.TryParse(from, out var parsedFrom);
        var toIsValid = DateRangeInputParser.TryParse(to, out var parsedTo);
        if (!fromIsValid) ModelState.AddModelError(nameof(ReportFilterViewModel.From), "Enter the From date as MM/DD/YYYY.");
        if (!toIsValid) ModelState.AddModelError(nameof(ReportFilterViewModel.To), "Enter the To date as MM/DD/YYYY.");

        var filter = new ReportFilterViewModel
        {
            From = parsedFrom,
            To = parsedTo
        };
        return filter;
    }

    private bool TryValidateFilter(ReportFilterViewModel filter)
    {
        var validationResults = filter.Validate(new ValidationContext(filter)).ToList();
        foreach (var result in validationResults)
        {
            foreach (var memberName in result.MemberNames)
            {
                ModelState.AddModelError(memberName, result.ErrorMessage ?? "Invalid date range.");
            }
        }

        return ModelState.IsValid && validationResults.Count == 0;
    }
}

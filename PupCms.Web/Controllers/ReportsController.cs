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
    public IActionResult Index(DateTime? from, DateTime? to)
    {
        var filter = CreateFilter(from, to);
        return View(filter);
    }

    [HttpGet]
    public async Task<IActionResult> CompletionRate(DateTime? from, DateTime? to)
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
    public async Task<IActionResult> MissedFollowUps(DateTime? from, DateTime? to)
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
    public async Task<IActionResult> VisitsPerCollege(DateTime? from, DateTime? to)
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
    public async Task<IActionResult> TopComplaints(DateTime? from, DateTime? to)
    {
        var filter = CreateFilter(from, to);
        if (!TryValidateFilter(filter))
        {
            return View(new TopComplaintsReportViewModel { Filter = filter });
        }

        var model = await _reportService.GetTopComplaintsAsync(filter);
        return View(model);
    }

    private static ReportFilterViewModel CreateFilter(DateTime? from, DateTime? to)
    {
        var filter = new ReportFilterViewModel
        {
            From = from,
            To = to
        };
        filter.ApplyDefaultRange();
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

        return validationResults.Count == 0;
    }
}

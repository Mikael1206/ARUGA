using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PupCms.Web.Models;
using PupCms.Web.Services;
using PupCms.Web.ViewModels;

namespace PupCms.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public sealed class AdminController : Controller
{
    private readonly IAccountService _accountService;
    private readonly IAuditService _auditService;

    public AdminController(IAccountService accountService, IAuditService auditService)
    {
        _accountService = accountService;
        _auditService = auditService;
    }

    [HttpGet]
    public async Task<IActionResult> Accounts()
    {
        var accounts = await _accountService.GetPendingAccountsAsync();
        return View(accounts);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(string id)
    {
        var result = await _accountService.ApproveAsync(id);
        TempData["AccountMessage"] = result.Succeeded
            ? "The account was approved."
            : string.Join(" ", result.Errors);

        if (result.Succeeded)
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (!string.IsNullOrWhiteSpace(userId))
            {
                await _auditService.LogAsync(userId, "Approved", "ApplicationUser", id);
            }
        }

        return RedirectToAction(nameof(Accounts));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(string id)
    {
        var result = await _accountService.RejectAsync(id);
        TempData["AccountMessage"] = result.Succeeded
            ? "The account was rejected."
            : string.Join(" ", result.Errors);

        if (result.Succeeded)
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (!string.IsNullOrWhiteSpace(userId))
            {
                await _auditService.LogAsync(userId, "Rejected", "ApplicationUser", id);
            }
        }

        return RedirectToAction(nameof(Accounts));
    }

    [HttpGet]
    public async Task<IActionResult> AuditLog(string? userId, DateTime? from, DateTime? to)
    {
        var model = new AuditLogListViewModel
        {
            UserId = userId,
            From = from,
            To = to,
            Users = await _auditService.GetUsersAsync(),
            Items = await _auditService.GetAsync(userId, from, to)
        };

        return View(model);
    }
}

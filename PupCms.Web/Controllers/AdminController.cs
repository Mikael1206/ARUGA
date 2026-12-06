using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PupCms.Web.Models;
using PupCms.Web.Services;

namespace PupCms.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public sealed class AdminController : Controller
{
    private readonly IAccountService _accountService;

    public AdminController(IAccountService accountService)
    {
        _accountService = accountService;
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
        return RedirectToAction(nameof(Accounts));
    }
}

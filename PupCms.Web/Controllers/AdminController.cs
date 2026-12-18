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
        var accounts = await _accountService.GetManagedAccountsAsync();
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

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Activate(string id)
    {
        var result = await _accountService.ActivateAsync(id);
        TempData["AccountMessage"] = result.Succeeded
            ? "The account was activated."
            : string.Join(" ", result.Errors);

        if (result.Succeeded)
        {
            await LogAdminActionAsync("Activated", id);
        }

        return RedirectToAction(nameof(Accounts));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(string id)
    {
        var result = await _accountService.DeactivateAsync(id);
        TempData["AccountMessage"] = result.Succeeded
            ? "The account was deactivated."
            : string.Join(" ", result.Errors);

        if (result.Succeeded)
        {
            await LogAdminActionAsync("Deactivated", id);
        }

        return RedirectToAction(nameof(Accounts));
    }

    [HttpGet]
    public async Task<IActionResult> AuditLog(string? userId, string? from, string? to)
    {
        var fromIsValid = DateRangeInputParser.TryParse(from, out var parsedFrom);
        var toIsValid = DateRangeInputParser.TryParse(to, out var parsedTo);
        if (!fromIsValid) ModelState.AddModelError(nameof(AuditLogListViewModel.From), "Enter the From date as MM/DD/YYYY.");
        if (!toIsValid) ModelState.AddModelError(nameof(AuditLogListViewModel.To), "Enter the To date as MM/DD/YYYY.");

        var model = new AuditLogListViewModel
        {
            UserId = userId,
            From = parsedFrom,
            To = parsedTo,
            Users = await _auditService.GetUsersAsync(),
        };

        if (ModelState.IsValid)
        {
            foreach (var result in model.Validate(new System.ComponentModel.DataAnnotations.ValidationContext(model)))
            {
                foreach (var memberName in result.MemberNames)
                {
                    ModelState.AddModelError(memberName, result.ErrorMessage ?? "Invalid date range.");
                }
            }
        }

        model.From = model.From?.Date;
        model.To = model.To?.Date;
        model.Items = ModelState.IsValid
            ? await _auditService.GetAsync(userId, model.From, model.To)
            : [];
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> AdminUsers()
    {
        var admins = await _accountService.GetAdminAccountsAsync();
        return View(admins);
    }

    [HttpGet]
    public IActionResult CreateAdminUser()
    {
        return View(new CreateAdminUserViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateAdminUser(CreateAdminUserViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _accountService.CreateAdminAsync(model);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }
            return View(model);
        }

        TempData["AdminUserMessage"] = "Admin account created successfully.";
        return RedirectToAction(nameof(AdminUsers));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeactivateAdmin(string id)
    {
        var result = await _accountService.DeactivateAdminAsync(id);
        TempData["AdminUserMessage"] = result.Succeeded
            ? "The admin account was deactivated."
            : string.Join(" ", result.Errors);

        if (result.Succeeded)
        {
            await LogAdminActionAsync("DeactivatedAdmin", id);
        }

        return RedirectToAction(nameof(AdminUsers));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ActivateAdmin(string id)
    {
        var result = await _accountService.ActivateAdminAsync(id);
        TempData["AdminUserMessage"] = result.Succeeded
            ? "The admin account was activated."
            : string.Join(" ", result.Errors);

        if (result.Succeeded)
        {
            await LogAdminActionAsync("ActivatedAdmin", id);
        }

        return RedirectToAction(nameof(AdminUsers));
    }

    private async Task LogAdminActionAsync(string action, string entityId)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (!string.IsNullOrWhiteSpace(userId))
        {
            await _auditService.LogAsync(userId, action, "ApplicationUser", entityId);
        }
    }
}

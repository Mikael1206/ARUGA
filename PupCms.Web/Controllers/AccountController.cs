using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PupCms.Web.Models;

namespace PupCms.Web.Controllers;

[AllowAnonymous]
public sealed class AccountController : Controller
{
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string username, string? returnUrl = null)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            ModelState.AddModelError(string.Empty, "Enter a username.");
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        var role = username.Trim().ToLowerInvariant() switch
        {
            "professor" or "prof" => AppRoles.Professor,
            "student" => AppRoles.Student,
            _ => AppRoles.Admin
        };

        var claims = new[]
        {
            new Claim(ClaimTypes.Name, username.Trim()),
            new Claim(ClaimTypes.Role, role)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties { IsPersistent = true });

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Register()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Register(string username)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            ModelState.AddModelError(string.Empty, "Enter a username.");
            return View();
        }

        TempData["RegistrationMessage"] = "Registration is ready for your account service. Please log in.";
        return RedirectToAction(nameof(Login));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }
}

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PupCms.Web.Data;
using PupCms.Web.Models;
using PupCms.Web.ViewModels;

namespace PupCms.Web.Services;

public sealed class AccountService : IAccountService
{
    private const string IdNumberClaimType = "IdNumber";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ApplicationDbContext _db;

    public AccountService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ApplicationDbContext db)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _db = db;
    }

    public async Task<LoginResult> CheckLoginAsync(string email, string password)
    {
        var user = await _userManager.FindByEmailAsync(email.Trim());
        if (user is null)
        {
            return new LoginResult { Error = "Invalid email or password." };
        }

        if (!user.IsApproved)
        {
            return new LoginResult
            {
                User = user,
                Error = "Your account is pending approval or has been deactivated."
            };
        }

        var result = await _signInManager.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
        if (result.IsLockedOut)
        {
            return new LoginResult
            {
                User = user,
                Error = "This account is locked after too many failed attempts. Try again in 15 minutes."
            };
        }

        if (!result.Succeeded)
        {
            return new LoginResult { Error = "Invalid email or password." };
        }

        return new LoginResult { User = user };
    }

    public async Task<IReadOnlyList<string>> GetRolesAsync(ApplicationUser user)
    {
        var roles = await _userManager.GetRolesAsync(user);
        return roles.ToArray();
    }

    public async Task<AccountOperationResult> RegisterAsync(RegisterViewModel model)
    {
        if (model.Role != AppRoles.Student && model.Role != AppRoles.Professor)
        {
            return AccountOperationResult.Failed("Admin accounts cannot be registered.");
        }

        var email = model.Email.Trim();
        var fullName = model.FullName.Trim();
        var studentIdNumber = model.Role == AppRoles.Student
            ? model.StudentIdNumber?.Trim()
            : null;

        if (model.Role == AppRoles.Student && string.IsNullOrWhiteSpace(studentIdNumber))
        {
            return AccountOperationResult.Failed("Student ID number is required for students.");
        }

        if (model.Role == AppRoles.Student)
        {
            if (!StudentIdNumberRules.IsValid(studentIdNumber))
            {
                return AccountOperationResult.Failed(
                    "Enter a student ID in the format YYYY-12345-MN-0. The year cannot be in the future.");
            }

            var claimExists = await _db.UserClaims.AnyAsync(claim =>
                claim.ClaimType == IdNumberClaimType && claim.ClaimValue == studentIdNumber);
            if (claimExists)
            {
                return AccountOperationResult.Failed("That student ID number is already registered.");
            }

            var patientAlreadyLinked = await _db.Patients.AnyAsync(patient =>
                patient.IdNumber == studentIdNumber && patient.UserId != null);
            if (patientAlreadyLinked)
            {
                return AccountOperationResult.Failed("That student ID number is already linked to an account.");
            }
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = fullName,
            IsApproved = false,
            LockoutEnabled = true,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            return AccountOperationResult.Failed(createResult);
        }

        var roleResult = await _userManager.AddToRoleAsync(user, model.Role);
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            return AccountOperationResult.Failed(roleResult);
        }

        if (model.Role == AppRoles.Student)
        {
            var claimResult = await _userManager.AddClaimAsync(user,
                new System.Security.Claims.Claim(IdNumberClaimType, studentIdNumber!));
            if (!claimResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);
                return AccountOperationResult.Failed(claimResult);
            }
        }

        return AccountOperationResult.Success();
    }

    public async Task<IReadOnlyList<PendingAccountViewModel>> GetPendingAccountsAsync()
    {
        var users = await _db.Users
            .Where(user => !user.IsApproved
                && (!user.LockoutEnd.HasValue || user.LockoutEnd.Value <= DateTimeOffset.UtcNow))
            .OrderByDescending(user => user.CreatedAt)
            .ToListAsync();

        var pending = new List<PendingAccountViewModel>();
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            var role = roles.FirstOrDefault(candidate =>
                candidate == AppRoles.Student || candidate == AppRoles.Professor);
            if (role is null)
            {
                continue;
            }

            string? studentIdNumber = null;
            if (role == AppRoles.Student)
            {
                var claims = await _userManager.GetClaimsAsync(user);
                studentIdNumber = claims
                    .FirstOrDefault(claim => claim.Type == IdNumberClaimType)?.Value;
            }

            pending.Add(new PendingAccountViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? user.UserName ?? string.Empty,
                Role = role,
                StudentIdNumber = studentIdNumber,
                CreatedAt = user.CreatedAt
            });
        }

        return pending;
    }

    public async Task<IReadOnlyList<PendingAccountViewModel>> GetManagedAccountsAsync()
    {
        var patientIdByUserId = new Dictionary<string, string>();
        var patientRows = await _db.Patients
            .Where(patient => patient.UserId != null)
            .Select(patient => new { patient.UserId, patient.IdNumber })
            .ToListAsync();
        foreach (var row in patientRows)
        {
            if (row.UserId is not null)
            {
                patientIdByUserId.TryAdd(row.UserId, row.IdNumber ?? string.Empty);
            }
        }

        var users = await _db.Users
            .OrderBy(user => user.FullName)
            .ToListAsync();

        var accounts = new List<PendingAccountViewModel>();
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            var role = roles.FirstOrDefault(candidate =>
                candidate == AppRoles.Student || candidate == AppRoles.Professor);
            if (role is null)
            {
                continue;
            }

            string? studentIdNumber = null;
            if (role == AppRoles.Student)
            {
                var claims = await _userManager.GetClaimsAsync(user);
                studentIdNumber = claims
                    .FirstOrDefault(claim => claim.Type == IdNumberClaimType)?.Value;
                if (string.IsNullOrWhiteSpace(studentIdNumber)
                    && patientIdByUserId.TryGetValue(user.Id, out var fallback))
                {
                    studentIdNumber = string.IsNullOrWhiteSpace(fallback) ? null : fallback;
                }
            }

            accounts.Add(new PendingAccountViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? user.UserName ?? string.Empty,
                Role = role,
                StudentIdNumber = studentIdNumber,
                CreatedAt = user.CreatedAt,
                IsApproved = user.IsApproved,
                IsDeactivated = !user.IsApproved
                    && user.LockoutEnd.HasValue
                    && user.LockoutEnd.Value > DateTimeOffset.UtcNow
            });
        }

        accounts.Sort((a, b) =>
        {
            var aPending = !a.IsApproved && !a.IsDeactivated;
            var bPending = !b.IsApproved && !b.IsDeactivated;
            if (aPending != bPending) return aPending ? -1 : 1;
            return b.CreatedAt.CompareTo(a.CreatedAt);
        });

        return accounts;
    }

    public async Task<AccountOperationResult> ApproveAsync(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null || user.IsApproved
            || (user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTimeOffset.UtcNow))
        {
            return AccountOperationResult.Failed("The account is no longer waiting for approval.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        if (roles.All(role => role != AppRoles.Student && role != AppRoles.Professor))
        {
            return AccountOperationResult.Failed("Only pending Student or Professor accounts can be approved.");
        }

        user.IsApproved = true;
        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            return AccountOperationResult.Failed(updateResult);
        }

        if (roles.Contains(AppRoles.Student))
        {
            var claims = await _userManager.GetClaimsAsync(user);
            var studentIdNumber = claims.FirstOrDefault(claim => claim.Type == IdNumberClaimType)?.Value;
            if (!string.IsNullOrWhiteSpace(studentIdNumber))
            {
                var patient = await _db.Patients.SingleOrDefaultAsync(candidate =>
                    candidate.IdNumber == studentIdNumber && candidate.UserId == null);
                if (patient is not null)
                {
                    patient.UserId = user.Id;
                    await _db.SaveChangesAsync();
                }
            }
        }

        return AccountOperationResult.Success();
    }

    public async Task<AccountOperationResult> RejectAsync(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null || user.IsApproved
            || (user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTimeOffset.UtcNow))
        {
            return AccountOperationResult.Failed("The account is no longer waiting for approval.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        if (roles.All(role => role != AppRoles.Student && role != AppRoles.Professor))
        {
            return AccountOperationResult.Failed("Only pending Student or Professor accounts can be rejected.");
        }

        var deleteResult = await _userManager.DeleteAsync(user);
        return deleteResult.Succeeded
            ? AccountOperationResult.Success()
            : AccountOperationResult.Failed(deleteResult);
    }

    public async Task<AccountOperationResult> DeactivateAsync(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return AccountOperationResult.Failed("The account could not be found.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        if (roles.All(role => role != AppRoles.Student && role != AppRoles.Professor))
        {
            return AccountOperationResult.Failed("Only Student or Professor accounts can be deactivated.");
        }

        user.IsApproved = false;
        user.LockoutEnabled = true;
        user.LockoutEnd = DateTimeOffset.MaxValue;
        var result = await _userManager.UpdateAsync(user);
        return result.Succeeded
            ? AccountOperationResult.Success()
            : AccountOperationResult.Failed(result);
    }

    public async Task<AccountOperationResult> ActivateAsync(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return AccountOperationResult.Failed("The account could not be found.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        if (roles.All(role => role != AppRoles.Student && role != AppRoles.Professor))
        {
            return AccountOperationResult.Failed("Only Student or Professor accounts can be activated.");
        }

        user.IsApproved = true;
        user.LockoutEnd = null;
        user.AccessFailedCount = 0;
        var result = await _userManager.UpdateAsync(user);
        return result.Succeeded
            ? AccountOperationResult.Success()
            : AccountOperationResult.Failed(result);
    }

    public async Task<IReadOnlyList<AdminUserViewModel>> GetAdminAccountsAsync()
    {
        var users = await _db.Users
            .OrderBy(user => user.FullName)
            .ToListAsync();

        var admins = new List<AdminUserViewModel>();
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            if (!roles.Contains(AppRoles.Admin))
            {
                continue;
            }

            admins.Add(new AdminUserViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? user.UserName ?? string.Empty,
                CreatedAt = user.CreatedAt,
                IsApproved = user.IsApproved,
                IsDeactivated = !user.IsApproved
                    && user.LockoutEnd.HasValue
                    && user.LockoutEnd.Value > DateTimeOffset.UtcNow
            });
        }

        return admins;
    }

    public async Task<AccountOperationResult> CreateAdminAsync(CreateAdminUserViewModel model)
    {
        var email = model.Email.Trim();
        var fullName = model.FullName.Trim();

        var existingUser = await _userManager.FindByEmailAsync(email);
        if (existingUser is not null)
        {
            return AccountOperationResult.Failed("An account with this email already exists.");
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = fullName,
            IsApproved = true,
            LockoutEnabled = true,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            return AccountOperationResult.Failed(createResult);
        }

        var roleResult = await _userManager.AddToRoleAsync(user, AppRoles.Admin);
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            return AccountOperationResult.Failed(roleResult);
        }

        return AccountOperationResult.Success();
    }

    public async Task<AccountOperationResult> DeactivateAdminAsync(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return AccountOperationResult.Failed("The account could not be found.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        if (!roles.Contains(AppRoles.Admin))
        {
            return AccountOperationResult.Failed("Only Admin accounts can be deactivated.");
        }

        var adminCount = await _db.Users
            .Where(u => _db.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId ==
                _db.Roles.First(r => r.Name == AppRoles.Admin).Id))
            .CountAsync();

        if (adminCount <= 1 && user.IsApproved)
        {
            return AccountOperationResult.Failed("Cannot deactivate the last active admin account.");
        }

        user.IsApproved = false;
        user.LockoutEnabled = true;
        user.LockoutEnd = DateTimeOffset.MaxValue;
        var result = await _userManager.UpdateAsync(user);
        return result.Succeeded
            ? AccountOperationResult.Success()
            : AccountOperationResult.Failed(result);
    }

    public async Task<AccountOperationResult> ActivateAdminAsync(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return AccountOperationResult.Failed("The account could not be found.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        if (!roles.Contains(AppRoles.Admin))
        {
            return AccountOperationResult.Failed("Only Admin accounts can be activated.");
        }

        user.IsApproved = true;
        user.LockoutEnd = null;
        user.AccessFailedCount = 0;
        var result = await _userManager.UpdateAsync(user);
        return result.Succeeded
            ? AccountOperationResult.Success()
            : AccountOperationResult.Failed(result);
    }
}

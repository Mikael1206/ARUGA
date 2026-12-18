using Microsoft.AspNetCore.Identity;
using PupCms.Web.Models;
using PupCms.Web.ViewModels;

namespace PupCms.Web.Services;

public sealed record AccountOperationResult
{
    public bool Succeeded { get; init; }
    public IReadOnlyList<string> Errors { get; init; } = [];

    public static AccountOperationResult Success() => new() { Succeeded = true };

    public static AccountOperationResult Failed(params string[] errors) =>
        new() { Succeeded = false, Errors = errors };

    public static AccountOperationResult Failed(IdentityResult result) =>
        new()
        {
            Succeeded = result.Succeeded,
            Errors = result.Errors.Select(error => error.Description).ToArray()
        };
}

public sealed record LoginResult
{
    public ApplicationUser? User { get; init; }
    public string? Error { get; init; }
    public bool Succeeded => Error is null;
}

public interface IAccountService
{
    Task<LoginResult> CheckLoginAsync(string email, string password);
    Task<IReadOnlyList<string>> GetRolesAsync(ApplicationUser user);
    Task<AccountOperationResult> RegisterAsync(RegisterViewModel model);
    Task<IReadOnlyList<PendingAccountViewModel>> GetPendingAccountsAsync();
    Task<AccountOperationResult> ApproveAsync(string id);
    Task<AccountOperationResult> RejectAsync(string id);
    Task<IReadOnlyList<PendingAccountViewModel>> GetManagedAccountsAsync();
    Task<AccountOperationResult> DeactivateAsync(string id);
    Task<AccountOperationResult> ActivateAsync(string id);
    Task<IReadOnlyList<AdminUserViewModel>> GetAdminAccountsAsync();
    Task<AccountOperationResult> CreateAdminAsync(CreateAdminUserViewModel model);
    Task<AccountOperationResult> DeactivateAdminAsync(string id);
    Task<AccountOperationResult> ActivateAdminAsync(string id);
}

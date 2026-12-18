using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PupCms.Web.Data;
using PupCms.Web.Models;
using PupCms.Web.Services;

namespace PupCms.Tests;

public class AccountServiceManagedAccountsTests
{
    private static async Task<(AccountService service, ApplicationDbContext db, UserManager<ApplicationUser> um)>
        CreateAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection();
        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection));
        services.AddSingleton<Microsoft.AspNetCore.Http.IHttpContextAccessor,
            Microsoft.AspNetCore.Http.HttpContextAccessor>();
        services
            .AddIdentity<ApplicationUser, IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        var provider = services.BuildServiceProvider();

        var db = provider.GetRequiredService<ApplicationDbContext>();
        await db.Database.EnsureCreatedAsync();

        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var signInManager = provider.GetRequiredService<SignInManager<ApplicationUser>>();

        var service = new AccountService(userManager, signInManager, db);
        return (service, db, userManager);
    }

    [Test]
    public async Task StudentWithNoClaimButLinkedPatientGetsPatientIdNumber()
    {
        var (service, db, userManager) = await CreateAsync();

        await db.Roles.AddAsync(new IdentityRole("Student") { NormalizedName = "STUDENT" });
        await db.SaveChangesAsync();

        var student = new ApplicationUser
        {
            UserName = "student@test.com",
            Email = "student@test.com",
            FullName = "Test Student",
            IsApproved = true,
            CreatedAt = DateTime.UtcNow,
        };
        await userManager.CreateAsync(student, "Pa$$w0rd!");
        await userManager.AddToRoleAsync(student, "Student");

        var patient = new Patient
        {
            IdNumber = "2024-99999-MN-0",
            FirstName = "Test",
            LastName = "Student",
            UserId = student.Id,
        };
        await db.Patients.AddAsync(patient);
        await db.SaveChangesAsync();

        var result = await service.GetManagedAccountsAsync();

        var account = NunitHelpers.Single(result);
        Assert.AreEqual("2024-99999-MN-0", account.StudentIdNumber);
    }

    [Test]
    public async Task StudentWithClaimKeepsClaimValueOverPatientRecord()
    {
        var (service, db, userManager) = await CreateAsync();

        await db.Roles.AddAsync(new IdentityRole("Student") { NormalizedName = "STUDENT" });
        await db.SaveChangesAsync();

        var student = new ApplicationUser
        {
            UserName = "student2@test.com",
            Email = "student2@test.com",
            FullName = "Claim Student",
            IsApproved = true,
            CreatedAt = DateTime.UtcNow,
        };
        await userManager.CreateAsync(student, "Pa$$w0rd!");
        await userManager.AddToRoleAsync(student, "Student");
        await userManager.AddClaimAsync(student, new Claim("IdNumber", "CLAIM-12345"));

        var patient = new Patient
        {
            IdNumber = "2024-PATIENT-XX-0",
            FirstName = "Claim",
            LastName = "Student",
            UserId = student.Id,
        };
        await db.Patients.AddAsync(patient);
        await db.SaveChangesAsync();

        var result = await service.GetManagedAccountsAsync();

        var account = NunitHelpers.Single(result);
        Assert.AreEqual("CLAIM-12345", account.StudentIdNumber);
    }
}

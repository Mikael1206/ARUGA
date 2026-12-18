using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PupCms.Web.Data;
using PupCms.Web.Models;
using PupCms.Web.Models.Enums;

namespace PupCms.Tests;

public class DbSeederTests
{
    [Test]
    public async Task SeedAsync_CreatesExpectedDemoDataAndIsIdempotent()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection));
        services
            .AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();

        using var provider = services.BuildServiceProvider();

        await DbSeeder.SeedAsync(provider);
        await using (var seedScope = provider.CreateAsyncScope())
        {
            var seedDb = seedScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var existingPatient = await seedDb.Patients.FirstAsync();
            existingPatient.College = "Demo College of Science";
            existingPatient.Program = "Demo Program A";
            await seedDb.SaveChangesAsync();
        }
        await DbSeeder.SeedAsync(provider);

        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.AreEqual(3, await db.Roles.CountAsync());
        Assert.AreEqual(8, await db.Users.CountAsync());
        Assert.AreEqual(8, await db.Users.CountAsync(user => user.IsApproved));
        Assert.AreEqual(5, await db.Patients.CountAsync());
        Assert.AreEqual(5, await db.Patients.CountAsync(patient => patient.UserId != null));
        Assert.AreEqual(5, await db.Patients.CountAsync(patient =>
            patient.College == "CCIS" && patient.Program == "BSCS"));
        Assert.AreEqual(10, await db.Visits.CountAsync());
        Assert.AreEqual(8, await db.FollowUps.CountAsync());
        Assert.AreEqual(6, await db.Medicines.CountAsync());

        Assert.AreEqual(1, await (from userRole in db.UserRoles
                               join role in db.Roles on userRole.RoleId equals role.Id
                               where role.Name == "Admin"
                               select userRole).CountAsync());
        Assert.AreEqual(2, await (from userRole in db.UserRoles
                               join role in db.Roles on userRole.RoleId equals role.Id
                               where role.Name == "Professor"
                               select userRole).CountAsync());
        Assert.AreEqual(5, await (from userRole in db.UserRoles
                               join role in db.Roles on userRole.RoleId equals role.Id
                               where role.Name == "Student"
                               select userRole).CountAsync());

        var statuses = await db.FollowUps.Select(followUp => followUp.Status).ToListAsync();
        Assert.That(statuses, Does.Contain(FollowUpStatus.Scheduled));
        Assert.That(statuses, Does.Contain(FollowUpStatus.Completed));
        Assert.That(statuses, Does.Contain(FollowUpStatus.Missed));
        Assert.That(statuses, Does.Contain(FollowUpStatus.Rescheduled));
        Assert.That(statuses, Does.Contain(FollowUpStatus.Cancelled));
        Assert.IsTrue(await db.FollowUps.AnyAsync(followUp =>
            followUp.Status == FollowUpStatus.Scheduled && followUp.ScheduledDate < DateTime.UtcNow));

        Assert.AreEqual(2, await db.Medicines.CountAsync(medicine =>
            medicine.StockQuantity <= medicine.ReorderLevel));
        Assert.AreEqual(1, await db.Medicines.CountAsync(medicine =>
            medicine.ExpiryDate >= DateTime.UtcNow.Date &&
            medicine.ExpiryDate <= DateTime.UtcNow.Date.AddDays(30)));
    }
}

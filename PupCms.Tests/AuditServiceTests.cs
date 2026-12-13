using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PupCms.Web.Data;
using PupCms.Web.Models;
using PupCms.Web.Services;

namespace PupCms.Tests;

public class AuditServiceTests
{
    [Fact]
    public async Task LogAsync_SavesAuditEntry()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        db.Users.Add(new ApplicationUser
        {
            Id = "user-1",
            UserName = "admin@test.demo",
            Email = "admin@test.demo",
            FullName = "Test Admin",
            IsApproved = true
        });
        await db.SaveChangesAsync();

        var service = new AuditService(db);
        await service.LogAsync("user-1", "Created", "Patient", "42");

        var audit = await db.AuditLogs.SingleAsync();
        Assert.Equal("user-1", audit.UserId);
        Assert.Equal("Created", audit.Action);
        Assert.Equal("Patient", audit.EntityName);
        Assert.Equal("42", audit.EntityId);
    }

    [Fact]
    public async Task GetAsync_FiltersByUserAndInclusiveDateRange()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        db.Users.AddRange(
            new ApplicationUser { Id = "admin-1", UserName = "a@test.demo", Email = "a@test.demo", FullName = "Admin One", IsApproved = true },
            new ApplicationUser { Id = "admin-2", UserName = "b@test.demo", Email = "b@test.demo", FullName = "Admin Two", IsApproved = true });
        await db.SaveChangesAsync();

        db.AuditLogs.AddRange(
            new AuditLog { UserId = "admin-1", Action = "Created", EntityName = "Patient", EntityId = "1", Timestamp = new DateTime(2026, 12, 10, 10, 0, 0, DateTimeKind.Utc) },
            new AuditLog { UserId = "admin-1", Action = "Updated", EntityName = "Patient", EntityId = "2", Timestamp = new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc) },
            new AuditLog { UserId = "admin-2", Action = "Deleted", EntityName = "Medicine", EntityId = "3", Timestamp = new DateTime(2026, 12, 12, 12, 0, 0, DateTimeKind.Utc) });
        await db.SaveChangesAsync();

        var service = new AuditService(db);
        var items = await service.GetAsync("admin-1", new DateTime(2026, 12, 11), new DateTime(2026, 12, 12));

        var item = Assert.Single(items);
        Assert.Equal("Updated", item.Action);
        Assert.Equal("Admin One", item.UserName);
    }

    [Fact]
    public async Task GetUsersAsync_ReturnsDistinctAuditedUsers()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        db.Users.Add(new ApplicationUser
        {
            Id = "admin-1",
            UserName = "admin@test.demo",
            Email = "admin@test.demo",
            FullName = "Admin One",
            IsApproved = true
        });
        await db.SaveChangesAsync();

        db.AuditLogs.AddRange(
            new AuditLog { UserId = "admin-1", Action = "Created", EntityName = "Patient", EntityId = "1" },
            new AuditLog { UserId = "admin-1", Action = "Updated", EntityName = "Patient", EntityId = "1" });
        await db.SaveChangesAsync();

        var users = await new AuditService(db).GetUsersAsync();

        var user = Assert.Single(users);
        Assert.Equal("admin-1", user.UserId);
        Assert.Equal("Admin One", user.UserName);
    }

    private static ApplicationDbContext CreateDb(SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;
        return new ApplicationDbContext(options);
    }
}

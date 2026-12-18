using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PupCms.Web.Data;
using PupCms.Web.Models;
using PupCms.Web.Models.Enums;
using PupCms.Web.Services;
using PupCms.Web.ViewModels;

namespace PupCms.Tests;

public sealed class DashboardServiceTests
{
    [Test]
    public async Task GetDashboardAsync_CountsAndListsDashboardItems()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var adminRole = new IdentityRole
        {
            Id = "admin-role",
            Name = AppRoles.Admin,
            NormalizedName = AppRoles.Admin.ToUpperInvariant()
        };
        var studentRole = new IdentityRole
        {
            Id = "student-role",
            Name = AppRoles.Student,
            NormalizedName = AppRoles.Student.ToUpperInvariant()
        };
        var professorRole = new IdentityRole
        {
            Id = "professor-role",
            Name = AppRoles.Professor,
            NormalizedName = AppRoles.Professor.ToUpperInvariant()
        };
        var clinician = CreateUser("clinician", approved: true);
        var pendingStudent = CreateUser("pending-student", approved: false);
        var pendingProfessor = CreateUser("pending-professor", approved: false);
        var patient = CreatePatient();
        db.Roles.AddRange(adminRole, studentRole, professorRole);
        db.Users.AddRange(clinician, pendingStudent, pendingProfessor);
        db.UserRoles.AddRange(
            new IdentityUserRole<string> { UserId = clinician.Id, RoleId = adminRole.Id },
            new IdentityUserRole<string> { UserId = pendingStudent.Id, RoleId = studentRole.Id },
            new IdentityUserRole<string> { UserId = pendingProfessor.Id, RoleId = professorRole.Id });
        db.Patients.Add(patient);
        db.Medicines.AddRange(
            new Medicine { Name = "Low medicine", Unit = "tablets", StockQuantity = 2, ReorderLevel = 5, ExpiryDate = DateTime.Today.AddMonths(3) },
            new Medicine { Name = "Healthy stock", Unit = "tablets", StockQuantity = 10, ReorderLevel = 5, ExpiryDate = DateTime.Today.AddMonths(3) });
        await db.SaveChangesAsync();

        var visit = CreateVisit(patient.PatientId, clinician.Id);
        db.Visits.Add(visit);
        await db.SaveChangesAsync();
        db.FollowUps.AddRange(
            CreateFollowUp(visit.VisitId, patient.PatientId, clinician.Id, DateTime.Today.AddHours(23), "Due today"),
            CreateFollowUp(visit.VisitId, patient.PatientId, clinician.Id, DateTime.Today.AddDays(3), "Upcoming"),
            CreateFollowUp(visit.VisitId, patient.PatientId, clinician.Id, DateTime.Now.AddDays(-2), "Overdue"));
        await db.SaveChangesAsync();

        var dashboard = await new DashboardService(db).GetDashboardAsync();

        Assert.AreEqual(1, dashboard.DueTodayCount);
        Assert.AreEqual(1, dashboard.NextSevenDaysCount);
        Assert.AreEqual(1, dashboard.OverdueCount);
        Assert.AreEqual(1, dashboard.LowStockCount);
        Assert.AreEqual(2, dashboard.PendingApprovalsCount);
        Assert.AreEqual("Due today", NunitHelpers.Single(dashboard.DueTodayFollowUps).Reason);
        Assert.AreEqual("Upcoming", NunitHelpers.Single(dashboard.UpcomingFollowUps).Reason);
        Assert.AreEqual("Low medicine", NunitHelpers.Single(dashboard.LowStockMedicines).Name);
    }

    [Test]
    public async Task GetAllAsync_DateFiltersReturnOnlyMatchingFollowUps()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var clinician = CreateUser("filter-clinician", approved: true);
        var patient = CreatePatient();
        db.Users.Add(clinician);
        db.Patients.Add(patient);
        await db.SaveChangesAsync();
        var visit = CreateVisit(patient.PatientId, clinician.Id);
        db.Visits.Add(visit);
        await db.SaveChangesAsync();
        db.FollowUps.AddRange(
            CreateFollowUp(visit.VisitId, patient.PatientId, clinician.Id, DateTime.Today.AddHours(23), "Today"),
            CreateFollowUp(visit.VisitId, patient.PatientId, clinician.Id, DateTime.Today.AddDays(4), "Next week"),
            CreateFollowUp(visit.VisitId, patient.PatientId, clinician.Id, DateTime.Today.AddDays(-2), "Missed", FollowUpStatus.Missed));
        await db.SaveChangesAsync();

        var service = new FollowUpService(db);
        var today = await service.GetAllAsync(filter: "due-today");
        var upcoming = await service.GetAllAsync(filter: "next-seven-days");
        var overdue = await service.GetAllAsync(filter: nameof(FollowUpStatus.Missed));

        Assert.AreEqual("Today", NunitHelpers.Single(today.FollowUps).Reason);
        Assert.AreEqual("Next week", NunitHelpers.Single(upcoming.FollowUps).Reason);
        Assert.AreEqual("Missed", NunitHelpers.Single(overdue.FollowUps).Reason);
    }

    private static ApplicationDbContext CreateDb(SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;
        return new ApplicationDbContext(options);
    }

    private static ApplicationUser CreateUser(string id, bool approved) => new()
    {
        Id = id,
        UserName = $"{id}@pupcms.demo",
        NormalizedUserName = $"{id}@pupcms.demo".ToUpperInvariant(),
        Email = $"{id}@pupcms.demo",
        NormalizedEmail = $"{id}@pupcms.demo".ToUpperInvariant(),
        EmailConfirmed = true,
        FullName = id,
        IsApproved = approved
    };

    private static Patient CreatePatient() => new()
    {
        IdNumber = "2024-00001-MN-0",
        FirstName = "Demo",
        LastName = "Patient",
        Sex = "Female",
        DateOfBirth = new DateTime(2005, 1, 1),
        College = "Test College",
        Program = "Test Program",
        YearLevel = 1,
        ContactNo = "09123456789",
        EmergencyContactName = "Demo Contact",
        EmergencyContactNo = "09987654321"
    };

    private static Visit CreateVisit(int patientId, string clinicianId) => new()
    {
        PatientId = patientId,
        ClinicianId = clinicianId,
        VisitDate = DateTime.UtcNow,
        Complaint = "Routine check",
        Temperature = 36.8m,
        BloodPressure = "120/80",
        PulseRate = 72,
        Assessment = "Assessment",
        ActionTaken = "Action"
    };

    private static FollowUp CreateFollowUp(
        int visitId,
        int patientId,
        string clinicianId,
        DateTime scheduledDate,
        string reason,
        FollowUpStatus status = FollowUpStatus.Scheduled) => new()
    {
        VisitId = visitId,
        PatientId = patientId,
        AssignedClinicianId = clinicianId,
        ScheduledDate = scheduledDate,
        Reason = reason,
        Instructions = "Return to the clinic",
        Status = status
    };
}

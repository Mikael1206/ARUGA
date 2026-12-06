using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PupCms.Web.Data;
using PupCms.Web.Models;
using PupCms.Web.Models.Enums;
using PupCms.Web.Services;
using PupCms.Web.ViewModels;

namespace PupCms.Tests;

public class FollowUpServiceTests
{
    [Fact]
    public async Task CreateAsync_CreatesScheduledFollowUpForVisitAndApprovedStaffMember()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var staffRole = new IdentityRole { Id = "admin-role", Name = AppRoles.Admin, NormalizedName = AppRoles.Admin.ToUpperInvariant() };
        var clinician = CreateClinician("clinician-1");
        var patient = CreatePatient();
        db.Roles.Add(staffRole);
        db.Users.Add(clinician);
        db.UserRoles.Add(new IdentityUserRole<string> { UserId = clinician.Id, RoleId = staffRole.Id });
        db.Patients.Add(patient);
        await db.SaveChangesAsync();

        var visit = CreateVisit(patient.PatientId, clinician.Id);
        db.Visits.Add(visit);
        await db.SaveChangesAsync();

        var service = new FollowUpService(db);
        var result = await service.CreateAsync(new FollowUpCreateViewModel
        {
            VisitId = visit.VisitId,
            PatientId = patient.PatientId,
            AssignedClinicianId = clinician.Id,
            ScheduledDate = DateTime.Now.AddDays(2),
            Reason = "  Wound dressing check  ",
            Instructions = "  Return to the clinic  "
        });

        Assert.True(result.Succeeded);
        var followUp = await db.FollowUps.SingleAsync();
        Assert.Equal(visit.VisitId, followUp.VisitId);
        Assert.Equal(patient.PatientId, followUp.PatientId);
        Assert.Equal(clinician.Id, followUp.AssignedClinicianId);
        Assert.Equal(FollowUpStatus.Scheduled, followUp.Status);
        Assert.Equal(FollowUpOutcome.NotSet, followUp.Outcome);
        Assert.Equal("Wound dressing check", followUp.Reason);
        Assert.Equal("Return to the clinic", followUp.Instructions);
    }

    [Fact]
    public async Task CreateAsync_RejectsClinicianWithoutApprovedClinicStaffRole()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var clinician = CreateClinician("clinician-2");
        var patient = CreatePatient();
        db.Users.Add(clinician);
        db.Patients.Add(patient);
        await db.SaveChangesAsync();

        var visit = CreateVisit(patient.PatientId, clinician.Id);
        db.Visits.Add(visit);
        await db.SaveChangesAsync();

        var service = new FollowUpService(db);
        var result = await service.CreateAsync(new FollowUpCreateViewModel
        {
            VisitId = visit.VisitId,
            PatientId = patient.PatientId,
            AssignedClinicianId = clinician.Id,
            ScheduledDate = DateTime.Now.AddDays(2),
            Reason = "Review",
            Instructions = "Return to the clinic"
        });

        Assert.False(result.Succeeded);
        Assert.Contains("approved clinic staff", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(await db.FollowUps.ToListAsync());
    }

    [Fact]
    public async Task GetAllAsync_ReturnsFollowUpsWithPatientClinicianAndScheduledStatus()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var clinician = CreateClinician("clinician-3");
        var patient = CreatePatient();
        db.Users.Add(clinician);
        db.Patients.Add(patient);
        await db.SaveChangesAsync();

        var visit = CreateVisit(patient.PatientId, clinician.Id);
        db.Visits.Add(visit);
        await db.SaveChangesAsync();
        db.FollowUps.Add(new FollowUp
        {
            VisitId = visit.VisitId,
            PatientId = patient.PatientId,
            AssignedClinicianId = clinician.Id,
            ScheduledDate = DateTime.Now.AddDays(3),
            Reason = "Review",
            Instructions = "Return to the clinic",
            Status = FollowUpStatus.Scheduled
        });
        await db.SaveChangesAsync();

        var result = await new FollowUpService(db).GetAllAsync();

        var item = Assert.Single(result.FollowUps);
        Assert.Equal("Test Student", item.PatientName);
        Assert.Equal(patient.IdNumber, item.PatientIdNumber);
        Assert.Equal(clinician.FullName, item.AssignedClinicianName);
        Assert.Equal(nameof(FollowUpStatus.Scheduled), item.Status);
    }

    [Fact]
    public async Task GetAllAsync_FiltersByPatientIdNumberAndStatus()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var clinician = CreateClinician("clinician-search");
        var patient = CreatePatient();
        db.Users.Add(clinician);
        db.Patients.Add(patient);
        await db.SaveChangesAsync();

        var visit = CreateVisit(patient.PatientId, clinician.Id);
        db.Visits.Add(visit);
        await db.SaveChangesAsync();
        db.FollowUps.AddRange(
            new FollowUp
            {
                VisitId = visit.VisitId,
                PatientId = patient.PatientId,
                AssignedClinicianId = clinician.Id,
                ScheduledDate = DateTime.Now.AddDays(3),
                Reason = "Completed item",
                Instructions = "Return to the clinic",
                Status = FollowUpStatus.Completed
            },
            new FollowUp
            {
                VisitId = visit.VisitId,
                PatientId = patient.PatientId,
                AssignedClinicianId = clinician.Id,
                ScheduledDate = DateTime.Now.AddDays(4),
                Reason = "Scheduled item",
                Instructions = "Return to the clinic",
                Status = FollowUpStatus.Scheduled
            });
        await db.SaveChangesAsync();

        var result = await new FollowUpService(db).GetAllAsync("2024-00001", "Completed");

        var item = Assert.Single(result.FollowUps);
        Assert.Equal("Completed item", item.Reason);
        Assert.Equal("2024-00001-MN-0", item.PatientIdNumber);
        Assert.Equal("Completed", item.Status);
    }

    [Theory]
    [InlineData("Student")]
    [InlineData("Marie")]
    [InlineData("Test Marie Student")]
    [InlineData("Test Student")]
    public async Task GetAllAsync_SearchesPatientNameParts(string searchText)
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var clinician = CreateClinician("clinician-name-search");
        var patient = CreatePatient();
        patient.MiddleName = "Marie";
        db.Users.Add(clinician);
        db.Patients.Add(patient);
        await db.SaveChangesAsync();

        var visit = CreateVisit(patient.PatientId, clinician.Id);
        db.Visits.Add(visit);
        await db.SaveChangesAsync();
        db.FollowUps.Add(new FollowUp
        {
            VisitId = visit.VisitId,
            PatientId = patient.PatientId,
            AssignedClinicianId = clinician.Id,
            ScheduledDate = DateTime.Now.AddDays(3),
            Reason = "Name search",
            Instructions = "Return to the clinic",
            Status = FollowUpStatus.Scheduled
        });
        await db.SaveChangesAsync();

        var result = await new FollowUpService(db).GetAllAsync(searchText);

        Assert.Single(result.FollowUps);
    }

    private static ApplicationDbContext CreateDb(SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;
        return new ApplicationDbContext(options);
    }

    private static ApplicationUser CreateClinician(string id)
    {
        return new ApplicationUser
        {
            Id = id,
            UserName = $"{id}@pupcms.demo",
            NormalizedUserName = $"{id}@pupcms.demo".ToUpperInvariant(),
            Email = $"{id}@pupcms.demo",
            NormalizedEmail = $"{id}@pupcms.demo".ToUpperInvariant(),
            EmailConfirmed = true,
            FullName = "Demo Clinician",
            IsApproved = true
        };
    }

    private static Patient CreatePatient()
    {
        return new Patient
        {
            IdNumber = "2024-00001-MN-0",
            FirstName = "Test",
            LastName = "Student",
            Sex = "Female",
            DateOfBirth = new DateTime(2005, 1, 1),
            College = "Test College",
            Program = "Test Program",
            YearLevel = 1,
            ContactNo = "09123456789",
            EmergencyContactName = "Test Contact",
            EmergencyContactNo = "09987654321"
        };
    }

    private static Visit CreateVisit(int patientId, string clinicianId)
    {
        return new Visit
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
    }
}

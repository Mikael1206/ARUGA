using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PupCms.Web.Data;
using PupCms.Web.Models;
using PupCms.Web.Models.Enums;
using PupCms.Web.Services;
using PupCms.Web.ViewModels;

namespace PupCms.Tests;

public class VisitServiceTests
{
    [Fact]
    public async Task CreateAsync_CreatesVisitForSelectedPatientAndClinician()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var patient = CreatePatient();
        var clinician = new ApplicationUser
        {
            Id = "clinician-1",
            UserName = "clinician@pupcms.demo",
            Email = "clinician@pupcms.demo",
            EmailConfirmed = true,
            FullName = "Demo Clinician",
            IsApproved = true,
            CreatedAt = DateTime.UtcNow
        };
        db.Patients.Add(patient);
        db.Users.Add(clinician);
        await db.SaveChangesAsync();

        var service = new VisitService(db);
        var result = await service.CreateAsync(new VisitCreateViewModel
        {
            PatientId = patient.PatientId,
            VisitDate = DateTime.Today,
            Complaint = "Headache",
            Temperature = 36.8m,
            BloodPressure = "120/80",
            PulseRate = 72,
            Assessment = "Minor headache",
            ActionTaken = "Provided rest and hydration advice"
        }, clinician.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(patient.PatientId, result.PatientId);
        Assert.NotNull(result.VisitId);
        Assert.Equal(1, await db.Visits.CountAsync());
        Assert.True(await db.Visits.AnyAsync(visit => visit.VisitId == result.VisitId));
    }

    [Fact]
    public async Task DeleteAsync_BlocksVisitWithFollowUp()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var patient = CreatePatient();
        var clinician = new ApplicationUser
        {
            Id = "clinician-2",
            UserName = "clinician2@pupcms.demo",
            Email = "clinician2@pupcms.demo",
            EmailConfirmed = true,
            FullName = "Demo Clinician",
            IsApproved = true,
            CreatedAt = DateTime.UtcNow
        };
        db.Patients.Add(patient);
        db.Users.Add(clinician);
        await db.SaveChangesAsync();

        var visit = new Visit
        {
            PatientId = patient.PatientId,
            ClinicianId = clinician.Id,
            VisitDate = DateTime.UtcNow,
            Complaint = "Follow-up needed",
            Temperature = 37m,
            BloodPressure = "118/78",
            PulseRate = 74,
            Assessment = "Assessment",
            ActionTaken = "Action"
        };
        db.Visits.Add(visit);
        await db.SaveChangesAsync();

        db.FollowUps.Add(new FollowUp
        {
            VisitId = visit.VisitId,
            PatientId = patient.PatientId,
            AssignedClinicianId = clinician.Id,
            ScheduledDate = DateTime.UtcNow.AddDays(7),
            Reason = "Monitor symptoms",
            Instructions = "Return for review",
            Status = FollowUpStatus.Scheduled
        });
        await db.SaveChangesAsync();

        var service = new VisitService(db);
        var result = await service.DeleteAsync(visit.VisitId);

        Assert.False(result.Succeeded);
        Assert.Contains("follow-ups", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        Assert.True(await db.Visits.AnyAsync(candidate => candidate.VisitId == visit.VisitId));
    }

    private static ApplicationDbContext CreateDb(SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;
        return new ApplicationDbContext(options);
    }

    private static Patient CreatePatient()
    {
        return new Patient
        {
            IdNumber = "TEST-STUDENT-001",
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
}

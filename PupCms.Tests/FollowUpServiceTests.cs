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
    public async Task GetStudentFollowUpsAsync_ReturnsOnlyOwnFollowUpsIncludingInstructions()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var clinician = CreateClinician("clinician-student-view");
        var student1 = new ApplicationUser
        {
            Id = "student-follow-up-1",
            UserName = "student1@pupcms.demo",
            Email = "student1@pupcms.demo",
            FullName = "Student One",
            IsApproved = true
        };
        var student2 = new ApplicationUser
        {
            Id = "student-follow-up-2",
            UserName = "student2@pupcms.demo",
            Email = "student2@pupcms.demo",
            FullName = "Student Two",
            IsApproved = true
        };
        var patient1 = CreatePatient();
        patient1.UserId = student1.Id;
        var patient2 = CreatePatient();
        patient2.IdNumber = "2024-00002-MN-0";
        patient2.UserId = student2.Id;

        db.Users.AddRange(clinician, student1, student2);
        db.Patients.AddRange(patient1, patient2);
        await db.SaveChangesAsync();

        var visit1 = CreateVisit(patient1.PatientId, clinician.Id);
        var visit2 = CreateVisit(patient2.PatientId, clinician.Id);
        db.Visits.AddRange(visit1, visit2);
        await db.SaveChangesAsync();

        db.FollowUps.AddRange(
            new FollowUp
            {
                VisitId = visit1.VisitId,
                PatientId = patient1.PatientId,
                AssignedClinicianId = clinician.Id,
                ScheduledDate = DateTime.Now.AddDays(2),
                Reason = "Routine check",
                Instructions = "Return to the clinic",
                Status = FollowUpStatus.Scheduled
            },
            new FollowUp
            {
                VisitId = visit2.VisitId,
                PatientId = patient2.PatientId,
                AssignedClinicianId = clinician.Id,
                ScheduledDate = DateTime.Now.AddDays(3),
                Reason = "Other student check",
                Instructions = "Do not disclose this",
                Status = FollowUpStatus.Scheduled
            });
        await db.SaveChangesAsync();

        var result = await new FollowUpService(db).GetStudentFollowUpsAsync(student1.Id);

        var item = Assert.Single(result);
        Assert.Equal("Routine check", item.Reason);
        Assert.Equal("Return to the clinic", item.Instructions);
    }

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
    public async Task GetAllAsync_MarksOverdueScheduledFollowUpsMissedAndKeepsOverdueListVisible()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var clinician = CreateClinician("clinician-overdue");
        var patient = CreatePatient();
        db.Users.Add(clinician);
        db.Patients.Add(patient);
        await db.SaveChangesAsync();

        var visit = CreateVisit(patient.PatientId, clinician.Id);
        db.Visits.Add(visit);
        await db.SaveChangesAsync();

        var overdue = new FollowUp
        {
            VisitId = visit.VisitId,
            PatientId = patient.PatientId,
            AssignedClinicianId = clinician.Id,
            ScheduledDate = DateTime.Now.AddDays(-1),
            Reason = "Overdue review",
            Instructions = "Return to clinic",
            Status = FollowUpStatus.Scheduled
        };
        var future = new FollowUp
        {
            VisitId = visit.VisitId,
            PatientId = patient.PatientId,
            AssignedClinicianId = clinician.Id,
            ScheduledDate = DateTime.Now.AddDays(1),
            Reason = "Future review",
            Instructions = "Return to clinic",
            Status = FollowUpStatus.Scheduled
        };
        db.FollowUps.AddRange(overdue, future);
        await db.SaveChangesAsync();

        var result = await new FollowUpService(db).GetAllAsync(filter: nameof(FollowUpStatus.Missed));

        var missedItem = Assert.Single(result.FollowUps);
        Assert.Equal(overdue.FollowUpId, missedItem.FollowUpId);
        Assert.Equal(nameof(FollowUpStatus.Missed), missedItem.Status);
        Assert.Equal(FollowUpStatus.Missed,
            (await db.FollowUps.AsNoTracking()
                .SingleAsync(candidate => candidate.FollowUpId == overdue.FollowUpId)).Status);
        Assert.Equal(FollowUpStatus.Scheduled,
            (await db.FollowUps.AsNoTracking()
                .SingleAsync(candidate => candidate.FollowUpId == future.FollowUpId)).Status);

        var lateCompletion = await new FollowUpService(db).UpdateStatusAsync(
            overdue.FollowUpId,
            FollowUpStatus.Completed,
            FollowUpOutcome.Recovered,
            null,
            null,
            null);
        Assert.False(lateCompletion.Succeeded);
    }

    [Fact]
    public async Task GetAllAsync_MarksFollowUpOngoingDuringOneHourGracePeriod()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var clinician = CreateClinician("clinician-grace-list");
        var patient = CreatePatient();
        db.Users.Add(clinician);
        db.Patients.Add(patient);
        await db.SaveChangesAsync();

        var visit = CreateVisit(patient.PatientId, clinician.Id);
        db.Visits.Add(visit);
        await db.SaveChangesAsync();

        var followUp = new FollowUp
        {
            VisitId = visit.VisitId,
            PatientId = patient.PatientId,
            AssignedClinicianId = clinician.Id,
            ScheduledDate = DateTime.Now.AddMinutes(-30),
            Reason = "Grace period review",
            Instructions = "Return to clinic",
            Status = FollowUpStatus.Scheduled
        };
        db.FollowUps.Add(followUp);
        await db.SaveChangesAsync();

        var result = await new FollowUpService(db).GetAllAsync(filter: nameof(FollowUpStatus.Ongoing));

        var item = Assert.Single(result.FollowUps);
        Assert.Equal(followUp.FollowUpId, item.FollowUpId);
        Assert.Equal(nameof(FollowUpStatus.Ongoing), item.Status);
    }

    [Fact]
    public async Task UpdateStatusAsync_AllowsGracePeriodActionsAndReschedulesOngoingFollowUp()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var clinician = CreateClinician("clinician-grace-actions");
        var patient = CreatePatient();
        db.Users.Add(clinician);
        db.Patients.Add(patient);
        await db.SaveChangesAsync();

        var visit = CreateVisit(patient.PatientId, clinician.Id);
        db.Visits.Add(visit);
        await db.SaveChangesAsync();

        FollowUp NewGracePeriodFollowUp(string reason) => new()
        {
            VisitId = visit.VisitId,
            PatientId = patient.PatientId,
            AssignedClinicianId = clinician.Id,
            ScheduledDate = DateTime.Now.AddMinutes(-30),
            Reason = reason,
            Instructions = "Return to clinic",
            Status = FollowUpStatus.Scheduled
        };

        var completed = NewGracePeriodFollowUp("Complete during grace");
        var missed = NewGracePeriodFollowUp("Mark missed during grace");
        var cancelled = NewGracePeriodFollowUp("Cancel during grace");
        var rescheduled = NewGracePeriodFollowUp("Reschedule during grace");
        db.FollowUps.AddRange(completed, missed, cancelled, rescheduled);
        await db.SaveChangesAsync();
        var service = new FollowUpService(db);

        var completedResult = await service.UpdateStatusAsync(
            completed.FollowUpId,
            FollowUpStatus.Completed,
            FollowUpOutcome.Recovered,
            null,
            null,
            null);
        var missedResult = await service.UpdateStatusAsync(
            missed.FollowUpId,
            FollowUpStatus.Missed,
            FollowUpOutcome.NotSet,
            null,
            null,
            null);
        var cancelledResult = await service.UpdateStatusAsync(
            cancelled.FollowUpId,
            FollowUpStatus.Cancelled,
            FollowUpOutcome.NotSet,
            null,
            "Patient no longer needs the visit",
            null);
        var rescheduledResult = await service.RescheduleAsync(
            rescheduled.FollowUpId,
            DateTime.Now.AddDays(2));

        Assert.True(completedResult.Succeeded);
        Assert.Equal(FollowUpStatus.Completed, completed.Status);
        Assert.True(missedResult.Succeeded);
        Assert.Equal(FollowUpStatus.Missed, missed.Status);
        Assert.True(cancelledResult.Succeeded);
        Assert.Equal(FollowUpStatus.Cancelled, cancelled.Status);
        Assert.True(rescheduledResult.Succeeded);
        Assert.Equal(FollowUpStatus.Rescheduled, rescheduled.Status);
        Assert.True(await db.FollowUps.AnyAsync(candidate =>
            candidate.PreviousFollowUpId == rescheduled.FollowUpId
            && candidate.Status == FollowUpStatus.Scheduled));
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

    [Fact]
    public async Task UpdateStatusAsync_NeedsAnotherFollowUpCompletesAndCreatesLinkedScheduledRow()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var clinician = CreateClinician("clinician-outcome");
        var patient = CreatePatient();
        db.Users.Add(clinician);
        db.Patients.Add(patient);
        await db.SaveChangesAsync();
        var visit = CreateVisit(patient.PatientId, clinician.Id);
        db.Visits.Add(visit);
        await db.SaveChangesAsync();
        var original = new FollowUp
        {
            VisitId = visit.VisitId,
            PatientId = patient.PatientId,
            AssignedClinicianId = clinician.Id,
            ScheduledDate = DateTime.Now.AddDays(1),
            Reason = "Review symptoms",
            Instructions = "Return to clinic",
            Status = FollowUpStatus.Scheduled
        };
        db.FollowUps.Add(original);
        await db.SaveChangesAsync();

        var nextDate = DateTime.Now.AddDays(10);
        var result = await new FollowUpService(db).UpdateStatusAsync(
            original.FollowUpId,
            FollowUpStatus.Completed,
            FollowUpOutcome.NeedsAnotherFollowUp,
            "Symptoms persist",
            null,
            nextDate);

        Assert.True(result.Succeeded);
        Assert.Equal(FollowUpStatus.Completed, original.Status);
        Assert.Equal(FollowUpOutcome.NeedsAnotherFollowUp, original.Outcome);
        Assert.Equal("Symptoms persist", original.OutcomeNotes);
        Assert.NotNull(original.CompletedAt);
        var next = await db.FollowUps.SingleAsync(candidate => candidate.PreviousFollowUpId == original.FollowUpId);
        Assert.Equal(FollowUpStatus.Scheduled, next.Status);
        Assert.Equal(FollowUpOutcome.NotSet, next.Outcome);
        Assert.Equal(visit.VisitId, next.VisitId);
        Assert.Equal(patient.PatientId, next.PatientId);
        Assert.Equal(clinician.Id, next.AssignedClinicianId);
        Assert.Equal("Review symptoms", next.Reason);
        Assert.Equal("Return to clinic", next.Instructions);
        Assert.Equal(nextDate, next.ScheduledDate);
    }

    [Fact]
    public async Task UpdateStatusAsync_CancelRequiresReasonAndFinalRowsCannotBeChanged()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var clinician = CreateClinician("clinician-cancel");
        var patient = CreatePatient();
        db.Users.Add(clinician);
        db.Patients.Add(patient);
        await db.SaveChangesAsync();
        var visit = CreateVisit(patient.PatientId, clinician.Id);
        db.Visits.Add(visit);
        await db.SaveChangesAsync();
        var followUp = new FollowUp
        {
            VisitId = visit.VisitId,
            PatientId = patient.PatientId,
            AssignedClinicianId = clinician.Id,
            ScheduledDate = DateTime.Now.AddDays(1),
            Reason = "Review",
            Instructions = "Return to clinic",
            Status = FollowUpStatus.Scheduled
        };
        db.FollowUps.Add(followUp);
        await db.SaveChangesAsync();
        var service = new FollowUpService(db);

        var missingReason = await service.UpdateStatusAsync(
            followUp.FollowUpId, FollowUpStatus.Cancelled, FollowUpOutcome.NotSet, null, " ", null);
        Assert.False(missingReason.Succeeded);
        Assert.Equal(FollowUpStatus.Scheduled, followUp.Status);

        var cancelled = await service.UpdateStatusAsync(
            followUp.FollowUpId, FollowUpStatus.Cancelled, FollowUpOutcome.NotSet, null, "No longer needed", null);
        Assert.True(cancelled.Succeeded);
        Assert.Equal("No longer needed", followUp.CancellationReason);

        var editFinal = await service.UpdateStatusAsync(
            followUp.FollowUpId, FollowUpStatus.Completed, FollowUpOutcome.Recovered, null, null, null);
        Assert.False(editFinal.Succeeded);
        Assert.Equal(FollowUpStatus.Cancelled, followUp.Status);
        Assert.Equal("No longer needed", followUp.CancellationReason);
    }

    [Fact]
    public async Task RescheduleAsync_KeepsOriginalAsRescheduledAndLinksNewScheduledRow()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var clinician = CreateClinician("clinician-reschedule");
        var patient = CreatePatient();
        db.Users.Add(clinician);
        db.Patients.Add(patient);
        await db.SaveChangesAsync();
        var visit = CreateVisit(patient.PatientId, clinician.Id);
        db.Visits.Add(visit);
        await db.SaveChangesAsync();
        var originalDate = DateTime.Now.AddDays(2);
        var original = new FollowUp
        {
            VisitId = visit.VisitId,
            PatientId = patient.PatientId,
            AssignedClinicianId = clinician.Id,
            ScheduledDate = originalDate,
            Reason = "Review",
            Instructions = "Return to clinic",
            Status = FollowUpStatus.Scheduled
        };
        db.FollowUps.Add(original);
        await db.SaveChangesAsync();

        var newDate = DateTime.Now.AddDays(5);
        var result = await new FollowUpService(db).RescheduleAsync(original.FollowUpId, newDate);

        Assert.True(result.Succeeded);
        Assert.Equal(FollowUpStatus.Rescheduled, original.Status);
        Assert.Equal(originalDate, original.ScheduledDate);
        var replacement = await db.FollowUps.SingleAsync(candidate => candidate.PreviousFollowUpId == original.FollowUpId);
        Assert.Equal(FollowUpStatus.Scheduled, replacement.Status);
        Assert.Equal(newDate, replacement.ScheduledDate);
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

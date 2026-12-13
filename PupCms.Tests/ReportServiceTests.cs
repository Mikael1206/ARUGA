using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PupCms.Web.Data;
using PupCms.Web.Models;
using PupCms.Web.Models.Enums;
using PupCms.Web.Services;
using PupCms.Web.ViewModels;

namespace PupCms.Tests;

public class ReportServiceTests
{
    [Fact]
    public async Task GetCompletionRateAsync_ExcludesCancelledFollowUps()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var patient = CreatePatient("2026-00001");
        var clinician = CreateClinician("report-clinician-1");
        db.Patients.Add(patient);
        db.Users.Add(clinician);
        await db.SaveChangesAsync();

        var visit = CreateVisit(patient.PatientId, clinician.Id, new DateTime(2026, 1, 10));
        db.Visits.Add(visit);
        await db.SaveChangesAsync();

        db.FollowUps.AddRange(
            CreateFollowUp(visit.VisitId, patient.PatientId, clinician.Id, new DateTime(2026, 1, 15), FollowUpStatus.Completed),
            CreateFollowUp(visit.VisitId, patient.PatientId, clinician.Id, new DateTime(2026, 1, 16), FollowUpStatus.Scheduled),
            CreateFollowUp(visit.VisitId, patient.PatientId, clinician.Id, new DateTime(2026, 1, 17), FollowUpStatus.Cancelled));
        await db.SaveChangesAsync();

        var service = CreateReportService(db);
        var model = await service.GetCompletionRateAsync(CreateFilter(
            new DateTime(2026, 1, 1),
            new DateTime(2026, 1, 31)));

        Assert.Equal(2, model.EligibleCount);
        Assert.Equal(1, model.CompletedCount);
        Assert.Equal(50m, model.CompletionPercentage);
        Assert.DoesNotContain(model.StatusCounts, item => item.Status == nameof(FollowUpStatus.Cancelled));
    }

    [Fact]
    public async Task GetVisitsPerCollegeAsync_EndDateIsInclusive()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var patient = CreatePatient("2026-00002", "College A");
        var clinician = CreateClinician("report-clinician-2");
        db.Patients.Add(patient);
        db.Users.Add(clinician);
        await db.SaveChangesAsync();

        db.Visits.AddRange(
            CreateVisit(patient.PatientId, clinician.Id, new DateTime(2026, 2, 20, 23, 59, 59)),
            CreateVisit(patient.PatientId, clinician.Id, new DateTime(2026, 2, 21, 0, 0, 0)));
        await db.SaveChangesAsync();

        var model = await CreateReportService(db).GetVisitsPerCollegeAsync(CreateFilter(
            new DateTime(2026, 2, 20),
            new DateTime(2026, 2, 20)));

        Assert.Single(model.Items);
        Assert.Equal("College A", model.Items[0].College);
        Assert.Equal(1, model.Items[0].VisitCount);
    }

    [Fact]
    public async Task GetVisitsPerCollegeAsync_GroupsVisitsByCollege()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var patientA = CreatePatient("2026-00003", "College A");
        var patientB = CreatePatient("2026-00004", "College B");
        var clinician = CreateClinician("report-clinician-3");
        db.Patients.AddRange(patientA, patientB);
        db.Users.Add(clinician);
        await db.SaveChangesAsync();

        db.Visits.AddRange(
            CreateVisit(patientA.PatientId, clinician.Id, new DateTime(2026, 3, 10)),
            CreateVisit(patientA.PatientId, clinician.Id, new DateTime(2026, 3, 11)),
            CreateVisit(patientB.PatientId, clinician.Id, new DateTime(2026, 3, 12)));
        await db.SaveChangesAsync();

        var model = await CreateReportService(db).GetVisitsPerCollegeAsync(CreateFilter(
            new DateTime(2026, 3, 1),
            new DateTime(2026, 3, 31)));

        Assert.Equal(2, model.Items.Count);
        Assert.Equal("College A", model.Items[0].College);
        Assert.Equal(2, model.Items[0].VisitCount);
        Assert.Equal("College B", model.Items[1].College);
        Assert.Equal(1, model.Items[1].VisitCount);
    }

    [Fact]
    public async Task GetTopComplaintsAsync_TrimsGroupsCaseInsensitivelyAndCapsAtTen()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var patient = CreatePatient("2026-00005", "College C");
        var clinician = CreateClinician("report-clinician-4");
        db.Patients.Add(patient);
        db.Users.Add(clinician);
        await db.SaveChangesAsync();

        var complaints = new[]
        {
            "Headache", " headache ", "FEVER", "fever", "Cough",
            "Cold", "Dizziness", "Pain", "Injury", "Sore throat",
            "Fatigue", "Nausea"
        };
        foreach (var complaint in complaints)
        {
            db.Visits.Add(CreateVisit(
                patient.PatientId,
                clinician.Id,
                new DateTime(2026, 4, 10),
                complaint));
        }
        await db.SaveChangesAsync();

        var model = await CreateReportService(db).GetTopComplaintsAsync(CreateFilter(
            new DateTime(2026, 4, 1),
            new DateTime(2026, 4, 30)));

        Assert.Equal(10, model.Items.Count);
        var headache = model.Items.Single(item =>
            string.Equals(item.Complaint, "Headache", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(2, headache.Count);
        var fever = model.Items.Single(item =>
            string.Equals(item.Complaint, "Fever", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(2, fever.Count);
    }

    private static ApplicationDbContext CreateDb(SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;
        return new ApplicationDbContext(options);
    }

    private static ReportService CreateReportService(ApplicationDbContext db) =>
        new(db, new FollowUpService(db));

    private static ReportFilterViewModel CreateFilter(DateTime from, DateTime to) =>
        new()
        {
            From = from,
            To = to
        };

    private static Patient CreatePatient(string idNumber, string college = "Test College") =>
        new()
        {
            IdNumber = idNumber,
            FirstName = "Test",
            LastName = "Student",
            Sex = "Female",
            DateOfBirth = new DateTime(2005, 1, 1),
            College = college,
            Program = "Test Program",
            YearLevel = 1,
            ContactNo = "09123456789",
            EmergencyContactName = "Test Contact",
            EmergencyContactNo = "09987654321"
        };

    private static ApplicationUser CreateClinician(string id) =>
        new()
        {
            Id = id,
            UserName = $"{id}@pupcms.demo",
            Email = $"{id}@pupcms.demo",
            EmailConfirmed = true,
            FullName = "Report Clinician",
            IsApproved = true,
            CreatedAt = DateTime.UtcNow
        };

    private static Visit CreateVisit(
        int patientId,
        string clinicianId,
        DateTime visitDate,
        string complaint = "Test complaint") =>
        new()
        {
            PatientId = patientId,
            ClinicianId = clinicianId,
            VisitDate = visitDate,
            Complaint = complaint,
            Temperature = 36.8m,
            BloodPressure = "120/80",
            PulseRate = 72,
            Assessment = "Test assessment",
            ActionTaken = "Test action"
        };

    private static FollowUp CreateFollowUp(
        int visitId,
        int patientId,
        string clinicianId,
        DateTime scheduledDate,
        FollowUpStatus status) =>
        new()
        {
            VisitId = visitId,
            PatientId = patientId,
            AssignedClinicianId = clinicianId,
            ScheduledDate = scheduledDate,
            Reason = "Test follow-up",
            Instructions = "Test instructions",
            Status = status,
            Outcome = FollowUpOutcome.NotSet
        };
}

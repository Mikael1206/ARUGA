using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PupCms.Web.Data;
using PupCms.Web.Models;
using PupCms.Web.Services;

namespace PupCms.Tests;

public sealed class VisitDirectoryServiceTests
{
    [Fact]
    public async Task GetPatientVisitDirectoryAsync_SearchAndFiltersWorkTogether()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();
        await AddDirectoryDataAsync(db);

        var service = new VisitService(db, new MedicineService(db));

        var byName = await service.GetPatientVisitDirectoryAsync("Ana Cruz", null, null);
        var byId = await service.GetPatientVisitDirectoryAsync("2026-00123", null, null);
        var filtered = await service.GetPatientVisitDirectoryAsync("Cruz", "CCIS", 3);

        Assert.Single(byName.Patients);
        Assert.Equal("Ana Maria Cruz", byName.Patients[0].FullName);
        Assert.Single(byId.Patients);
        Assert.Equal("2026-00123-MN-0", byId.Patients[0].IdNumber);
        Assert.Single(filtered.Patients);
        Assert.Equal("Ada Lee Cruz", filtered.Patients[0].FullName);
        Assert.Equal(3, filtered.TotalPatients);
        Assert.Equal(new[] { "2", "3", "4" }, filtered.YearLevels.Select(item => item.Value));
        Assert.Contains(filtered.Colleges, item => item.Value == "CCIS");
    }

    [Fact]
    public async Task GetPatientVisitDirectoryAsync_UsesLatestVisitAndFormatsDate()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();
        await AddDirectoryDataAsync(db);

        var service = new VisitService(db, new MedicineService(db));

        var result = await service.GetPatientVisitDirectoryAsync(null, null, null);

        Assert.Equal(3, result.Patients.Count);
        Assert.Equal(new DateTime(2026, 12, 4), result.Patients[0].LastVisitDate);
        Assert.Equal("Dec 4, 2026", result.Patients[0].LastVisitDateText);
        Assert.Equal("2026-00123-MN-0", result.Patients[0].IdNumber);
    }

    [Fact]
    public void VisitsMenuItem_IsVisibleOnlyToAdmins()
    {
        var navigation = new NavigationService();

        Assert.Contains(navigation.GetMenuItems(AppRoles.Admin), item =>
            item.Text == "Visits" && item.Controller == "Visits" && item.Action == "Index");
        Assert.DoesNotContain(navigation.GetMenuItems(AppRoles.Student), item => item.Text == "Visits");
        Assert.DoesNotContain(navigation.GetMenuItems(AppRoles.Professor), item => item.Text == "Visits");
    }

    private static ApplicationDbContext CreateDb(SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;
        return new ApplicationDbContext(options);
    }

    private static async Task AddDirectoryDataAsync(ApplicationDbContext db)
    {
        var clinician = new ApplicationUser
        {
            Id = "directory-clinician",
            UserName = "directory-clinician@aruga.test",
            Email = "directory-clinician@aruga.test",
            EmailConfirmed = true,
            FullName = "Directory Clinician",
            IsApproved = true,
            CreatedAt = DateTime.UtcNow
        };
        var ana = CreatePatient("2026-00123-MN-0", "Ana", "Maria", "Cruz", "CCIS", "BSIT", 2);
        var ada = CreatePatient("2026-00456-MN-0", "Ada", "Lee", "Cruz", "CCIS", "BSCS", 3);
        var mark = CreatePatient("2026-00789-MN-0", "Mark", null, "Reyes", "COA", "BSA", 4);

        db.Users.Add(clinician);
        db.Patients.AddRange(ana, ada, mark);
        await db.SaveChangesAsync();

        db.Visits.AddRange(
            CreateVisit(ana.PatientId, clinician.Id, new DateTime(2026, 12, 1)),
            CreateVisit(ana.PatientId, clinician.Id, new DateTime(2026, 12, 4)),
            CreateVisit(ada.PatientId, clinician.Id, new DateTime(2026, 11, 28)),
            CreateVisit(mark.PatientId, clinician.Id, new DateTime(2026, 12, 3)));
        await db.SaveChangesAsync();
    }

    private static Patient CreatePatient(
        string idNumber,
        string firstName,
        string? middleName,
        string lastName,
        string college,
        string program,
        int yearLevel) =>
        new()
        {
            IdNumber = idNumber,
            FirstName = firstName,
            MiddleName = middleName,
            LastName = lastName,
            Sex = "Female",
            DateOfBirth = new DateTime(2005, 1, 1),
            College = college,
            Program = program,
            YearLevel = yearLevel,
            ContactNo = "09123456789",
            EmergencyContactName = "Test Contact",
            EmergencyContactNo = "09987654321"
        };

    private static Visit CreateVisit(int patientId, string clinicianId, DateTime visitDate) =>
        new()
        {
            PatientId = patientId,
            ClinicianId = clinicianId,
            VisitDate = visitDate,
            Complaint = "Test complaint",
            Temperature = 36.8m,
            BloodPressure = "120/80",
            PulseRate = 72,
            Assessment = "Test assessment",
            ActionTaken = "Test action"
        };
}

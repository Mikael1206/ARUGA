using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PupCms.Web.Data;
using PupCms.Web.Models;
using PupCms.Web.Services;

namespace PupCms.Tests;

public sealed class AdminCertificateListTests
{
    [Test]
    public async Task AdminListReturnsEveryIssuedCertificateWithReferenceAndStudentNameNewestFirst()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = await CreateDbAsync(connection);
        var fixture = await SeedAsync(db);

        var result = await new CertificateService(db, TimeProvider.System)
            .GetAdminCertificatesAsync(null);

        Assert.AreEqual(2, result.Count);
        Assert.AreEqual(fixture.NewerCertificate.ReferenceNo, result[0].ReferenceNo);
        Assert.AreEqual("Jordan Lee Example", result[0].StudentName);
        Assert.AreEqual(fixture.OlderCertificate.ReferenceNo, result[1].ReferenceNo);
        Assert.AreEqual("Casey Example", result[1].StudentName);
    }

    [TestCase("PUP-MC-00000001", "PUP-MC-00000001")]
    [TestCase("Jordan Lee", "PUP-MC-00000002")]
    public async Task AdminListSearchMatchesReferenceNumberOrStudentName(
        string searchTerm,
        string expectedReferenceNo)
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = await CreateDbAsync(connection);
        await SeedAsync(db);

        var result = await new CertificateService(db, TimeProvider.System)
            .GetAdminCertificatesAsync(searchTerm);

        var certificate = NunitHelpers.Single(result);
        Assert.AreEqual(expectedReferenceNo, certificate.ReferenceNo);
    }

    [Test]
    public async Task AdminListSearchWithoutMatchReturnsEmptyList()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = await CreateDbAsync(connection);
        await SeedAsync(db);

        var result = await new CertificateService(db, TimeProvider.System)
            .GetAdminCertificatesAsync("No Such Student");

        Assert.That(result, Is.Empty);
    }

    private static async Task<ApplicationDbContext> CreateDbAsync(SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;
        var db = new ApplicationDbContext(options);
        await db.Database.EnsureCreatedAsync();
        return db;
    }

    private static async Task<CertificateFixture> SeedAsync(ApplicationDbContext db)
    {
        var issuer = new ApplicationUser
        {
            Id = "demo-admin",
            UserName = "admin@pupcms.demo",
            Email = "admin@pupcms.demo",
            EmailConfirmed = true,
            FullName = "Demo Clinic Admin",
            IsApproved = true
        };
        var patientOne = CreatePatient("2024-00001-MN-0", "Casey", null, "Example");
        var patientTwo = CreatePatient("2024-00002-MN-0", "Jordan", "Lee", "Example");

        db.Users.Add(issuer);
        db.Patients.AddRange(patientOne, patientTwo);
        await db.SaveChangesAsync();

        var visitOne = CreateVisit(patientOne.PatientId, issuer.Id);
        var visitTwo = CreateVisit(patientTwo.PatientId, issuer.Id);
        db.Visits.AddRange(visitOne, visitTwo);
        await db.SaveChangesAsync();

        var olderCertificate = new MedicalCertificate
        {
            ReferenceNo = "PUP-MC-00000001",
            VisitId = visitOne.VisitId,
            PatientId = patientOne.PatientId,
            IssuedById = issuer.Id,
            IssuedDate = new DateTime(2026, 12, 10),
            ExcusedFrom = new DateTime(2026, 12, 10),
            ExcusedTo = new DateTime(2026, 12, 11)
        };
        var newerCertificate = new MedicalCertificate
        {
            ReferenceNo = "PUP-MC-00000002",
            VisitId = visitTwo.VisitId,
            PatientId = patientTwo.PatientId,
            IssuedById = issuer.Id,
            IssuedDate = new DateTime(2026, 12, 12),
            ExcusedFrom = new DateTime(2026, 12, 12),
            ExcusedTo = new DateTime(2026, 12, 13)
        };
        db.MedicalCertificates.AddRange(olderCertificate, newerCertificate);
        await db.SaveChangesAsync();

        return new CertificateFixture(olderCertificate, newerCertificate);
    }

    private static Patient CreatePatient(
        string idNumber,
        string firstName,
        string? middleName,
        string lastName) =>
        new()
        {
            IdNumber = idNumber,
            FirstName = firstName,
            MiddleName = middleName,
            LastName = lastName,
            Sex = "Female",
            DateOfBirth = new DateTime(2005, 1, 1),
            College = "CCIS",
            Program = "BSCS",
            YearLevel = 2,
            ContactNo = "09123456789",
            EmergencyContactName = "Demo Contact",
            EmergencyContactNo = "09987654321"
        };

    private static Visit CreateVisit(int patientId, string clinicianId) =>
        new()
        {
            PatientId = patientId,
            ClinicianId = clinicianId,
            VisitDate = new DateTime(2026, 12, 9),
            Complaint = "Demo-only complaint",
            Temperature = 36.8m,
            BloodPressure = "120/80",
            PulseRate = 72,
            Assessment = "Demo-only assessment",
            ActionTaken = "Demo-only action"
        };

    private sealed record CertificateFixture(
        MedicalCertificate OlderCertificate,
        MedicalCertificate NewerCertificate);
}

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PupCms.Web.Data;
using PupCms.Web.Models;
using PupCms.Web.Services;

namespace PupCms.Tests;

public sealed class CertificateListTests
{
    [Test]
    public async Task UnsharedCertificate_ReturnsNotSharedAndVisitDateAndIssuerName()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = await CreateDbAsync(connection);
        await SeedUnsharedAsync(db);

        var result = await new CertificateService(db, TimeProvider.System)
            .GetAdminCertificatesAsync(null);

        var certificate = NunitHelpers.Single(result);
        Assert.AreEqual("Not shared", certificate.ShareStatus);
        Assert.IsFalse(certificate.IsShared);
        Assert.AreEqual(new DateTime(2026, 12, 9), certificate.VisitDate);
        Assert.AreEqual("Demo Clinic Admin", certificate.IssuedByName);
    }

    [Test]
    public async Task CertificateWithActiveShare_ReturnsSharedWithProfessorName()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = await CreateDbAsync(connection);
        await SeedWithActiveShareAsync(db);

        var result = await new CertificateService(db, TimeProvider.System)
            .GetAdminCertificatesAsync(null);

        var certificate = NunitHelpers.Single(result);
        Assert.AreEqual("Shared with Prof. Eleanor Vance", certificate.ShareStatus);
        Assert.IsTrue(certificate.IsShared);
    }

    [Test]
    public async Task CertificateWithOnlyRevokedShare_ReturnsNotShared()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = await CreateDbAsync(connection);
        await SeedWithRevokedShareAsync(db);

        var result = await new CertificateService(db, TimeProvider.System)
            .GetAdminCertificatesAsync(null);

        var certificate = NunitHelpers.Single(result);
        Assert.AreEqual("Not shared", certificate.ShareStatus);
        Assert.IsFalse(certificate.IsShared);
    }

    [TestCase("PUP-MC-00000001", true)]
    [TestCase("pup-mc-00000001", true)]
    [TestCase("Jordan", true)]
    [TestCase("jordan lee", true)]
    [TestCase("NoMatch", false)]
    public async Task SearchMatchesByReferenceOrNameCaseInsensitive(string searchTerm, bool expectedAny)
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = await CreateDbAsync(connection);
        await SeedUnsharedAsync(db);

        var result = await new CertificateService(db, TimeProvider.System)
            .GetAdminCertificatesAsync(searchTerm);

        Assert.AreEqual(expectedAny, result.Count > 0);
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

    private static async Task SeedUnsharedAsync(ApplicationDbContext db)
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
        var patient = new Patient
        {
            IdNumber = "2024-00001-MN-0",
            FirstName = "Jordan",
            MiddleName = "Lee",
            LastName = "Example",
            Sex = "Female",
            DateOfBirth = new DateTime(2005, 1, 1),
            College = "CCIS",
            Program = "BSCS",
            YearLevel = 2,
            ContactNo = "09123456789",
            EmergencyContactName = "Demo Contact",
            EmergencyContactNo = "09987654321"
        };
        db.Users.Add(issuer);
        db.Patients.Add(patient);
        await db.SaveChangesAsync();

        var visit = new Visit
        {
            PatientId = patient.PatientId,
            ClinicianId = issuer.Id,
            VisitDate = new DateTime(2026, 12, 9),
            Complaint = "Demo complaint",
            Temperature = 36.8m,
            BloodPressure = "120/80",
            PulseRate = 72,
            Assessment = "Demo assessment",
            ActionTaken = "Demo action"
        };
        db.Visits.Add(visit);
        await db.SaveChangesAsync();

        db.MedicalCertificates.Add(new MedicalCertificate
        {
            ReferenceNo = "PUP-MC-00000001",
            VisitId = visit.VisitId,
            PatientId = patient.PatientId,
            IssuedById = issuer.Id,
            IssuedDate = new DateTime(2026, 12, 10),
            ExcusedFrom = new DateTime(2026, 12, 10),
            ExcusedTo = new DateTime(2026, 12, 11)
        });
        await db.SaveChangesAsync();
    }

    private static async Task SeedWithActiveShareAsync(ApplicationDbContext db)
    {
        await SeedUnsharedAsync(db);

        var professor = new ApplicationUser
        {
            Id = "prof-vance",
            UserName = "vance@pupcms.demo",
            Email = "vance@pupcms.demo",
            EmailConfirmed = true,
            FullName = "Prof. Eleanor Vance",
            IsApproved = true
        };
        db.Users.Add(professor);
        await db.SaveChangesAsync();

        var certificate = await db.MedicalCertificates.SingleAsync();
        db.CertificateShares.Add(new CertificateShare
        {
            CertificateId = certificate.CertificateId,
            ProfessorId = professor.Id,
            SharedAt = new DateTime(2026, 12, 10, 14, 0, 0)
        });
        await db.SaveChangesAsync();
    }

    private static async Task SeedWithRevokedShareAsync(ApplicationDbContext db)
    {
        await SeedWithActiveShareAsync(db);

        var share = await db.CertificateShares.SingleAsync();
        share.RevokedAt = new DateTime(2026, 12, 11);
        await db.SaveChangesAsync();
    }
}

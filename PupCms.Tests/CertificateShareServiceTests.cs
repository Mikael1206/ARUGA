using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PupCms.Web.Data;
using PupCms.Web.Models;
using PupCms.Web.Services;

namespace PupCms.Tests;

public sealed class CertificateShareServiceTests
{
    [Test]
    public async Task ProfessorListContainsOnlyActiveSharesForProfessor()
    {
        await using var db = await CreateDbAsync();
        var fixture = await SeedAsync(db);
        var service = new CertificateShareService(db, new AuditService(db));

        await service.ShareAsync(fixture.Certificate1.CertificateId, fixture.Professor1.Id, fixture.Student1.Id);
        await service.ShareAsync(fixture.Certificate2.CertificateId, fixture.Professor2.Id, fixture.Student2.Id);

        var result = await service.GetProfessorCertificatesAsync(fixture.Professor1.Id, null);

        NunitHelpers.Single(result);
        Assert.AreEqual(fixture.Certificate1.CertificateId, result[0].CertificateId);
    }

    [Test]
    public async Task RevokedShareIsExcludedAndRefused()
    {
        await using var db = await CreateDbAsync();
        var fixture = await SeedAsync(db);
        var service = new CertificateShareService(db, new AuditService(db));
        await service.ShareAsync(fixture.Certificate1.CertificateId, fixture.Professor1.Id, fixture.Student1.Id);
        var share = await db.CertificateShares.SingleAsync();

        await service.RevokeAsync(share.ShareId, fixture.Student1.Id);

        Assert.That(await service.GetProfessorCertificatesAsync(fixture.Professor1.Id, null), Is.Empty);
        Assert.IsNull(await service.GetProfessorCertificateAsync(
            fixture.Certificate1.CertificateId,
            fixture.Professor1.Id));
    }

    [Test]
    public async Task ProfessorCannotOpenShareForAnotherProfessorOrUnsharedCertificate()
    {
        await using var db = await CreateDbAsync();
        var fixture = await SeedAsync(db);
        var service = new CertificateShareService(db, new AuditService(db));
        await service.ShareAsync(fixture.Certificate1.CertificateId, fixture.Professor1.Id, fixture.Student1.Id);

        Assert.IsNull(await service.GetProfessorCertificateAsync(
            fixture.Certificate1.CertificateId,
            fixture.Professor2.Id));
        Assert.IsNull(await service.GetProfessorCertificateAsync(
            fixture.Certificate2.CertificateId,
            fixture.Professor1.Id));
    }

    [Test]
    public async Task StudentCannotShareOrRevokeAnotherStudentsCertificate()
    {
        await using var db = await CreateDbAsync();
        var fixture = await SeedAsync(db);
        var service = new CertificateShareService(db, new AuditService(db));

        var shareResult = await service.ShareAsync(
            fixture.Certificate2.CertificateId,
            fixture.Professor1.Id,
            fixture.Student1.Id);
        Assert.IsFalse(shareResult.Succeeded);

        await service.ShareAsync(
            fixture.Certificate1.CertificateId,
            fixture.Professor1.Id,
            fixture.Student1.Id);
        var share = await db.CertificateShares.SingleAsync();
        var revokeResult = await service.RevokeAsync(share.ShareId, fixture.Student2.Id);

        Assert.IsFalse(revokeResult.Succeeded);
        Assert.IsNull(share.RevokedAt);
    }

    [Test]
    public async Task NameSearchOnlyMatchesWithinProfessorSharedCertificates()
    {
        await using var db = await CreateDbAsync();
        var fixture = await SeedAsync(db);
        var service = new CertificateShareService(db, new AuditService(db));
        await service.ShareAsync(fixture.Certificate1.CertificateId, fixture.Professor1.Id, fixture.Student1.Id);

        NunitHelpers.Single(await service.GetProfessorCertificatesAsync(fixture.Professor1.Id, "Student"));
        Assert.That(await service.GetProfessorCertificatesAsync(fixture.Professor1.Id, "Other"), Is.Empty);
    }

    [Test]
    public async Task ShareOptionsAreOwnedByStudentAndSearchApprovedProfessorsByNameOrEmail()
    {
        await using var db = await CreateDbAsync();
        var fixture = await SeedAsync(db);
        var service = new CertificateShareService(db, new AuditService(db));

        var options = await service.GetShareOptionsAsync(
            fixture.Certificate1.CertificateId,
            fixture.Student1.Id,
            "Professor Beta");
        Assert.IsNotNull(options);
        var professor = NunitHelpers.Single(options.Professors);
        Assert.AreEqual(fixture.Professor2.Id, professor.ProfessorId);
        Assert.AreEqual(fixture.Professor2.Email, professor.Identity);

        Assert.IsNull(await service.GetShareOptionsAsync(
            fixture.Certificate2.CertificateId,
            fixture.Student1.Id,
            null));
    }

    [Test]
    public async Task CanShareTwoProfessorsDuplicateIsRefusedAndOneRevocationKeepsOtherActive()
    {
        await using var db = await CreateDbAsync();
        var fixture = await SeedAsync(db);
        var service = new CertificateShareService(db, new AuditService(db));

        Assert.IsTrue((await service.ShareAsync(
            fixture.Certificate1.CertificateId,
            fixture.Professor1.Id,
            fixture.Student1.Id)).Succeeded);
        Assert.IsTrue((await service.ShareAsync(
            fixture.Certificate1.CertificateId,
            fixture.Professor2.Id,
            fixture.Student1.Id)).Succeeded);

        var duplicate = await service.ShareAsync(
            fixture.Certificate1.CertificateId,
            fixture.Professor1.Id,
            fixture.Student1.Id);
        Assert.IsFalse(duplicate.Succeeded);
        Assert.AreEqual(2, await db.CertificateShares.CountAsync(
            share => share.CertificateId == fixture.Certificate1.CertificateId
                && share.RevokedAt == null));

        var firstShare = await db.CertificateShares
            .SingleAsync(share => share.CertificateId == fixture.Certificate1.CertificateId
                && share.ProfessorId == fixture.Professor1.Id);
        Assert.IsTrue((await service.RevokeAsync(firstShare.ShareId, fixture.Student1.Id)).Succeeded);

        NunitHelpers.Single(await db.CertificateShares.Where(
            share => share.CertificateId == fixture.Certificate1.CertificateId
                && share.RevokedAt == null).ToListAsync());
    }

    [Test]
    public async Task RevokedProfessorCanBeSharedWithAgainAsNewRow()
    {
        await using var db = await CreateDbAsync();
        var fixture = await SeedAsync(db);
        var service = new CertificateShareService(db, new AuditService(db));

        Assert.IsTrue((await service.ShareAsync(
            fixture.Certificate1.CertificateId,
            fixture.Professor1.Id,
            fixture.Student1.Id)).Succeeded);
        var original = await db.CertificateShares
            .SingleAsync(share => share.CertificateId == fixture.Certificate1.CertificateId
                && share.ProfessorId == fixture.Professor1.Id);

        Assert.IsTrue((await service.RevokeAsync(original.ShareId, fixture.Student1.Id)).Succeeded);
        Assert.IsTrue((await service.ShareAsync(
            fixture.Certificate1.CertificateId,
            fixture.Professor1.Id,
            fixture.Student1.Id)).Succeeded);

        Assert.AreEqual(2, await db.CertificateShares.CountAsync(
            share => share.CertificateId == fixture.Certificate1.CertificateId
                && share.ProfessorId == fixture.Professor1.Id));
        Assert.AreEqual(1, await db.CertificateShares.CountAsync(
            share => share.CertificateId == fixture.Certificate1.CertificateId
                && share.ProfessorId == fixture.Professor1.Id
                && share.RevokedAt == null));
    }

    [Test]
    public async Task ExpiredCertificateCannotBeSharedButTodayIsStillValid()
    {
        await using var db = await CreateDbAsync();
        var fixture = await SeedAsync(db);
        var service = new CertificateShareService(db, new AuditService(db));

        fixture.Certificate1.ExcusedTo = DateTime.Today;
        await db.SaveChangesAsync();
        Assert.IsTrue((await service.ShareAsync(
            fixture.Certificate1.CertificateId,
            fixture.Professor1.Id,
            fixture.Student1.Id)).Succeeded);

        fixture.Certificate2.ExcusedTo = DateTime.Today.AddDays(-1);
        await db.SaveChangesAsync();
        var expired = await service.ShareAsync(
            fixture.Certificate2.CertificateId,
            fixture.Professor2.Id,
            fixture.Student2.Id);
        Assert.IsFalse(expired.Succeeded);
        Assert.That(await db.CertificateShares.Where(
            share => share.CertificateId == fixture.Certificate2.CertificateId).ToListAsync(), Is.Empty);
    }

    [Test]
    public async Task ShareOptionsExcludeActiveProfessorsAndFilterByName()
    {
        await using var db = await CreateDbAsync();
        var fixture = await SeedAsync(db);
        var service = new CertificateShareService(db, new AuditService(db));

        await service.ShareAsync(
            fixture.Certificate1.CertificateId,
            fixture.Professor1.Id,
            fixture.Student1.Id);

        var options = await service.GetShareOptionsAsync(
            fixture.Certificate1.CertificateId,
            fixture.Student1.Id,
            "Beta");
        Assert.IsNotNull(options);
        var beta = NunitHelpers.Single(options.Professors);
        Assert.AreEqual(fixture.Professor2.Id, beta.ProfessorId);

        var excluded = await service.GetShareOptionsAsync(
            fixture.Certificate1.CertificateId,
            fixture.Student1.Id,
            "Alpha");
        Assert.IsNotNull(excluded);
        Assert.That(excluded.Professors, Is.Empty);
        NunitHelpers.Single(excluded.SharedProfessors);
    }

    [Test]
    public async Task RefusedViewWritesNoAuditAndAllowedViewWritesOne()
    {
        await using var db = await CreateDbAsync();
        var fixture = await SeedAsync(db);
        var service = new CertificateShareService(db, new AuditService(db));

        Assert.IsNull(await service.GetProfessorCertificateAsync(
            fixture.Certificate1.CertificateId,
            fixture.Professor1.Id));
        Assert.That(await db.AuditLogs.ToListAsync(), Is.Empty);

        await service.ShareAsync(fixture.Certificate1.CertificateId, fixture.Professor1.Id, fixture.Student1.Id);
        Assert.IsNotNull(await service.GetProfessorCertificateAsync(
            fixture.Certificate1.CertificateId,
            fixture.Professor1.Id));

        var audits = await db.AuditLogs.OrderBy(audit => audit.Timestamp).ToListAsync();
        Assert.AreEqual(2, audits.Count);

        var sharedAudit = audits.Single(audit => audit.Action == "Shared");
        Assert.AreEqual("MedicalCertificate", sharedAudit.EntityName);
        Assert.AreEqual(fixture.Certificate1.CertificateId.ToString(), sharedAudit.EntityId);
        Assert.AreEqual(fixture.Student1.Id, sharedAudit.UserId);

        var viewedAudit = audits.Single(audit => audit.Action == "Viewed");
        Assert.AreEqual("MedicalCertificate", viewedAudit.EntityName);
        Assert.AreEqual(fixture.Certificate1.CertificateId.ToString(), viewedAudit.EntityId);
        Assert.AreEqual(fixture.Professor1.Id, viewedAudit.UserId);
    }

    private static async Task<ApplicationDbContext> CreateDbAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;
        var db = new ApplicationDbContext(options);
        await db.Database.EnsureCreatedAsync();
        return db;
    }

    private static async Task<Fixture> SeedAsync(ApplicationDbContext db)
    {
        var studentRole = new IdentityRole { Id = "student-role", Name = AppRoles.Student, NormalizedName = "STUDENT" };
        var professorRole = new IdentityRole { Id = "professor-role", Name = AppRoles.Professor, NormalizedName = "PROFESSOR" };
        db.Roles.AddRange(studentRole, professorRole);

        var student1 = CreateUser("student-1", "Student One");
        var student2 = CreateUser("student-2", "Other Student");
        var professor1 = CreateUser("professor-1", "Professor Alpha");
        var professor2 = CreateUser("professor-2", "Professor Beta");
        db.Users.AddRange(student1, student2, professor1, professor2);
        db.Set<IdentityUserRole<string>>().AddRange(
            new IdentityUserRole<string> { UserId = student1.Id, RoleId = studentRole.Id },
            new IdentityUserRole<string> { UserId = student2.Id, RoleId = studentRole.Id },
            new IdentityUserRole<string> { UserId = professor1.Id, RoleId = professorRole.Id },
            new IdentityUserRole<string> { UserId = professor2.Id, RoleId = professorRole.Id });

        var patient1 = CreatePatient("patient-1", student1.Id, "Student", "One");
        var patient2 = CreatePatient("patient-2", student2.Id, "Other", "Student");
        db.Patients.AddRange(patient1, patient2);
        await db.SaveChangesAsync();

        var visit1 = CreateVisit(patient1, professor1);
        var visit2 = CreateVisit(patient2, professor1);
        db.Visits.AddRange(visit1, visit2);
        await db.SaveChangesAsync();

        var certificate1 = CreateCertificate("PUP-MC-TEST-1", visit1, patient1, professor1);
        var certificate2 = CreateCertificate("PUP-MC-TEST-2", visit2, patient2, professor1);
        db.MedicalCertificates.AddRange(certificate1, certificate2);
        await db.SaveChangesAsync();

        return new Fixture(student1, student2, professor1, professor2, certificate1, certificate2);
    }

    private static ApplicationUser CreateUser(string id, string fullName) => new()
    {
        Id = id,
        UserName = $"{id}@pupcms.demo",
        Email = $"{id}@pupcms.demo",
        FullName = fullName,
        IsApproved = true,
        CreatedAt = DateTime.UtcNow
    };

    private static Patient CreatePatient(string idNumber, string userId, string firstName, string lastName) => new()
    {
        UserId = userId,
        IdNumber = idNumber,
        FirstName = firstName,
        LastName = lastName,
        Sex = "Female",
        DateOfBirth = new DateTime(2005, 1, 1),
        College = "Test College",
        Program = "Test Program",
        YearLevel = 1,
        ContactNo = "09000000000",
        EmergencyContactName = "Demo",
        EmergencyContactNo = "09000000001"
    };

    private static Visit CreateVisit(Patient patient, ApplicationUser clinician) => new()
    {
        Patient = patient,
        Clinician = clinician,
        VisitDate = DateTime.Today,
        Complaint = "Test",
        Temperature = 36.5m,
        BloodPressure = "120/80",
        PulseRate = 72,
        Assessment = "Test assessment",
        ActionTaken = "Test action"
    };

    private static MedicalCertificate CreateCertificate(
        string referenceNo,
        Visit visit,
        Patient patient,
        ApplicationUser clinician) => new()
    {
        ReferenceNo = referenceNo,
        Visit = visit,
        Patient = patient,
        IssuedBy = clinician,
        IssuedDate = DateTime.Today,
        ExcusedFrom = DateTime.Today,
        ExcusedTo = DateTime.Today.AddDays(1),
        Remarks = "Rest"
    };

    private sealed record Fixture(
        ApplicationUser Student1,
        ApplicationUser Student2,
        ApplicationUser Professor1,
        ApplicationUser Professor2,
        MedicalCertificate Certificate1,
        MedicalCertificate Certificate2);
}

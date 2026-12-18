using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PupCms.Web.Controllers;
using PupCms.Web.Data;
using PupCms.Web.Models;
using PupCms.Web.Models.Enums;
using PupCms.Web.Services;

namespace PupCms.Tests;

public sealed class StudentPortalServiceTests
{
    [Test]
    public async Task S408_TC01_GetStudentFollowUpsAsync_ReturnsOnlyOwnFollowUpsInDateOrder()
    {
        await using var scenario = await TestScenario.CreateAsync();

        var followUps = await scenario.FollowUpService.GetStudentFollowUpsAsync(TestScenario.FirstStudentId);

        Assert.AreEqual(new[] { scenario.FirstStudentEarlierFollowUpId, scenario.FirstStudentLaterFollowUpId }, followUps.Select(followUp => followUp.FollowUpId));
        foreach (var followUp in followUps)
        {
            Assert.That(followUp.Reason, Does.Not.Contain("Student Two"));
        }
        Assert.AreEqual("Instructions for student one.", followUps[0].Instructions);
    }

    [Test]
    public async Task S408_TC02_GetStudentFollowUpDetailsAsync_ReturnsNothingForAnotherStudentsFollowUp()
    {
        await using var scenario = await TestScenario.CreateAsync();

        var followUp = await scenario.FollowUpService.GetStudentFollowUpDetailsAsync(
            scenario.SecondStudentFollowUpId,
            TestScenario.FirstStudentId);

        Assert.IsNull(followUp);
    }

    [Test]
    public async Task S408_TC03_GetStudentCertificatesAsync_ReturnsOnlyOwnCertificates()
    {
        await using var scenario = await TestScenario.CreateAsync();

        var certificates = await scenario.CertificateService.GetStudentCertificatesAsync(TestScenario.FirstStudentId);

        var certificate = NunitHelpers.Single(certificates);
        Assert.AreEqual("PUP-MC-STUDENT-ONE", certificate.ReferenceNo);
        Assert.IsTrue(certificate.HasActiveShare);
    }

    [Test]
    public async Task S408_TC04_GetStudentCertificateAsync_ReturnsNothingForAnotherStudentsCertificate()
    {
        await using var scenario = await TestScenario.CreateAsync();

        var certificate = await scenario.CertificateService.GetStudentCertificateAsync(
            scenario.SecondStudentCertificateId,
            TestScenario.FirstStudentId);

        Assert.IsNull(certificate);
    }

    [Test]
    public async Task S408_TC05_GetStudentDataAsync_ReturnsEmptyResultsWhenNoPatientIsLinked()
    {
        await using var scenario = await TestScenario.CreateAsync();

        var followUps = await scenario.FollowUpService.GetStudentFollowUpsAsync("unlinked-student");
        var certificates = await scenario.CertificateService.GetStudentCertificatesAsync("unlinked-student");

        Assert.That(followUps, Is.Empty);
        Assert.That(certificates, Is.Empty);
    }

    [Test]
    public async Task S408_TC06_GetStudentCertificatesAsync_TreatsRevokedSharesAsInactive()
    {
        await using var scenario = await TestScenario.CreateAsync();

        var certificates = await scenario.CertificateService.GetStudentCertificatesAsync(TestScenario.SecondStudentId);

        var certificate = NunitHelpers.Single(certificates);
        Assert.IsFalse(certificate.HasActiveShare);
    }

    [Test]
    public async Task OwnerGetsCertificateDetailsWithCertificateFields()
    {
        await using var scenario = await TestScenario.CreateAsync();

        var details = await scenario.CertificateService.GetStudentCertificateDetailsAsync(
            scenario.FirstStudentCertificateId,
            TestScenario.FirstStudentId);

        Assert.IsNotNull(details);
        Assert.AreEqual("PUP-MC-STUDENT-ONE", details.ReferenceNo);
        Assert.AreEqual("Student One Test", details.StudentName);
        Assert.AreEqual(1, details.YearLevel);
        Assert.AreEqual("Student one certificate remark", details.Remarks);
        Assert.AreEqual("Clinic User", details.IssuingClinician);
        Assert.AreEqual(DateTime.Today, details.IssuedDate);
        Assert.AreEqual(DateTime.Today, details.ExcusedFrom);
        Assert.AreEqual(DateTime.Today.AddDays(1), details.ExcusedTo);
    }

    [Test]
    public async Task DifferentStudentCannotGetAnotherStudentsCertificateDetails()
    {
        await using var scenario = await TestScenario.CreateAsync();

        var details = await scenario.CertificateService.GetStudentCertificateDetailsAsync(
            scenario.SecondStudentCertificateId,
            TestScenario.FirstStudentId);

        Assert.IsNull(details);
    }

    [Test]
    public async Task EmptyRemarksProduceNoneAndDetailsModelContainsNoVisitData()
    {
        await using var scenario = await TestScenario.CreateAsync();

        var details = await scenario.CertificateService.GetStudentCertificateDetailsAsync(
            scenario.SecondStudentCertificateId,
            TestScenario.SecondStudentId);

        Assert.IsNotNull(details);
        Assert.AreEqual("None", details.Remarks);

        var propertyNames = typeof(PupCms.Web.ViewModels.StudentCertificateDetailsViewModel)
            .GetProperties()
            .Select(property => property.Name)
            .ToHashSet(System.StringComparer.OrdinalIgnoreCase);

        Assert.IsFalse(propertyNames.Any(name => name.Contains("Diagnosis", StringComparison.OrdinalIgnoreCase)));
        Assert.IsFalse(propertyNames.Any(name => name.Contains("Assessment", StringComparison.OrdinalIgnoreCase)));
        Assert.IsFalse(propertyNames.Any(name => name.Contains("Visit", StringComparison.OrdinalIgnoreCase)));
    }

    [Test]
    public async Task OwnerGetsOnePagePdfWithDetailsAndExpectedFileName()
    {
        await using var scenario = await TestScenario.CreateAsync();
        var controller = CreateStudentPortalController(
            scenario.CertificateService,
            TestScenario.FirstStudentId);

        var result = await controller.DownloadCertificatePdf(scenario.FirstStudentCertificateId);

        Assert.That(result, Is.InstanceOf<FileContentResult>());
        var file = (FileContentResult)result;
        Assert.AreEqual("application/pdf", file.ContentType);
        Assert.AreEqual("Medical-Certificate-PUP-MC-STUDENT-ONE.pdf", file.FileDownloadName);
        var pdf = Encoding.ASCII.GetString(file.FileContents);
        Assert.That(pdf, Does.StartWith("%PDF-1.4"));
        Assert.That(pdf, Does.Contain("/Count 1"));
        Assert.That(pdf, Does.Contain("Student One Test"));
        Assert.That(pdf, Does.Contain("Student one certificate remark"));
        Assert.That(pdf, Does.Not.Contain("Test-only assessment"));
    }

    [Test]
    public async Task DifferentStudentCannotDownloadAnotherStudentsCertificatePdf()
    {
        await using var scenario = await TestScenario.CreateAsync();
        var controller = CreateStudentPortalController(
            scenario.CertificateService,
            TestScenario.FirstStudentId);

        var result = await controller.DownloadCertificatePdf(scenario.SecondStudentCertificateId);

        Assert.IsInstanceOf<NotFoundResult>(result);
    }

    private static StudentPortalController CreateStudentPortalController(
        ICertificateService certificateService,
        string userId)
    {
        var controller = new StudentPortalController(null!, null!, certificateService)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                        [new Claim(ClaimTypes.NameIdentifier, userId)],
                        "Test"))
                }
            }
        };

        return controller;
    }

    private sealed class TestScenario : IAsyncDisposable
    {
        public const string FirstStudentId = "student-one";
        public const string SecondStudentId = "student-two";

        private readonly SqliteConnection _connection;
        private readonly ApplicationDbContext _db;

        private TestScenario(
            SqliteConnection connection,
            ApplicationDbContext db,
            int firstStudentEarlierFollowUpId,
            int firstStudentLaterFollowUpId,
            int secondStudentFollowUpId,
            int firstStudentCertificateId,
            int secondStudentCertificateId)
        {
            _connection = connection;
            _db = db;
            FirstStudentEarlierFollowUpId = firstStudentEarlierFollowUpId;
            FirstStudentLaterFollowUpId = firstStudentLaterFollowUpId;
            SecondStudentFollowUpId = secondStudentFollowUpId;
            FirstStudentCertificateId = firstStudentCertificateId;
            SecondStudentCertificateId = secondStudentCertificateId;
            FollowUpService = new FollowUpService(db);
            CertificateService = new CertificateService(db, TimeProvider.System);
        }

        public int FirstStudentEarlierFollowUpId { get; }
        public int FirstStudentLaterFollowUpId { get; }
        public int SecondStudentFollowUpId { get; }
        public int FirstStudentCertificateId { get; }
        public int SecondStudentCertificateId { get; }
        public FollowUpService FollowUpService { get; }
        public CertificateService CertificateService { get; }

        public static async Task<TestScenario> CreateAsync()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlite(connection)
                .Options;
            var db = new ApplicationDbContext(options);
            await db.Database.EnsureCreatedAsync();

            var firstStudent = CreateUser(FirstStudentId, "Student One");
            var secondStudent = CreateUser(SecondStudentId, "Student Two");
            var clinician = CreateUser("clinic-user", "Clinic User");
            var professor = CreateUser("professor-user", "Professor User");
            db.Users.AddRange(firstStudent, secondStudent, clinician, professor);

            var firstPatient = CreatePatient(FirstStudentId, "Student One");
            var secondPatient = CreatePatient(SecondStudentId, "Student Two");
            db.Patients.AddRange(firstPatient, secondPatient);
            await db.SaveChangesAsync();

            var firstVisit = CreateVisit(firstPatient.PatientId, clinician.Id);
            var secondVisit = CreateVisit(secondPatient.PatientId, clinician.Id);
            db.Visits.AddRange(firstVisit, secondVisit);
            await db.SaveChangesAsync();

            var earlierFollowUp = CreateFollowUp(
                firstVisit,
                firstPatient.PatientId,
                clinician.Id,
                DateTime.Today.AddDays(1),
                "Student One earlier follow-up",
                "Instructions for student one.");
            var laterFollowUp = CreateFollowUp(
                firstVisit,
                firstPatient.PatientId,
                clinician.Id,
                DateTime.Today.AddDays(2),
                "Student One later follow-up",
                "Later instructions for student one.");
            var secondStudentFollowUp = CreateFollowUp(
                secondVisit,
                secondPatient.PatientId,
                clinician.Id,
                DateTime.Today,
                "Student Two follow-up",
                "Instructions for student two.");
            db.FollowUps.AddRange(earlierFollowUp, laterFollowUp, secondStudentFollowUp);

            var firstCertificate = CreateCertificate(
                firstVisit,
                firstPatient.PatientId,
                clinician.Id,
                "PUP-MC-STUDENT-ONE",
                "Student one certificate remark");
            var secondCertificate = CreateCertificate(
                secondVisit,
                secondPatient.PatientId,
                clinician.Id,
                "PUP-MC-STUDENT-TWO",
                null);
            db.MedicalCertificates.AddRange(firstCertificate, secondCertificate);
            await db.SaveChangesAsync();

            db.CertificateShares.AddRange(
                new CertificateShare
                {
                    CertificateId = firstCertificate.CertificateId,
                    ProfessorId = professor.Id,
                    SharedAt = DateTime.UtcNow.AddDays(-2)
                },
                new CertificateShare
                {
                    CertificateId = firstCertificate.CertificateId,
                    ProfessorId = professor.Id,
                    SharedAt = DateTime.UtcNow.AddDays(-3),
                    RevokedAt = DateTime.UtcNow.AddDays(-1)
                },
                new CertificateShare
                {
                    CertificateId = secondCertificate.CertificateId,
                    ProfessorId = professor.Id,
                    SharedAt = DateTime.UtcNow.AddDays(-2),
                    RevokedAt = DateTime.UtcNow.AddDays(-1)
                });
            await db.SaveChangesAsync();

            return new TestScenario(
                connection,
                db,
                earlierFollowUp.FollowUpId,
                laterFollowUp.FollowUpId,
                secondStudentFollowUp.FollowUpId,
                firstCertificate.CertificateId,
                secondCertificate.CertificateId);
        }

        public async ValueTask DisposeAsync()
        {
            await _db.DisposeAsync();
            await _connection.DisposeAsync();
        }

        private static ApplicationUser CreateUser(string id, string fullName) =>
            new()
            {
                Id = id,
                UserName = $"{id}@pupcms.test",
                Email = $"{id}@pupcms.test",
                EmailConfirmed = true,
                FullName = fullName,
                IsApproved = true
            };

        private static Patient CreatePatient(string userId, string name) =>
            new()
            {
                UserId = userId,
                IdNumber = $"ID-{userId}",
                FirstName = name,
                LastName = "Test",
                Sex = "Other",
                DateOfBirth = new DateTime(2000, 1, 1),
                College = "CCIS",
                Program = "BSCS",
                YearLevel = 1,
                ContactNo = "09000000000",
                EmergencyContactName = "Test Contact",
                EmergencyContactNo = "09100000000"
            };

        private static Visit CreateVisit(int patientId, string clinicianId) =>
            new()
            {
                PatientId = patientId,
                ClinicianId = clinicianId,
                VisitDate = DateTime.Today,
                Complaint = "Test-only complaint",
                Temperature = 36.5m,
                BloodPressure = "120/80",
                PulseRate = 70,
                Assessment = "Test-only assessment",
                ActionTaken = "Test-only action"
            };

        private static FollowUp CreateFollowUp(
            Visit visit,
            int patientId,
            string clinicianId,
            DateTime scheduledDate,
            string reason,
            string instructions) =>
            new()
            {
                Visit = visit,
                PatientId = patientId,
                AssignedClinicianId = clinicianId,
                ScheduledDate = scheduledDate,
                Reason = reason,
                Instructions = instructions,
                Status = FollowUpStatus.Scheduled
            };

        private static MedicalCertificate CreateCertificate(
            Visit visit,
            int patientId,
            string issuerId,
            string referenceNo,
            string? remarks) =>
            new()
            {
                Visit = visit,
                PatientId = patientId,
                IssuedById = issuerId,
                ReferenceNo = referenceNo,
                IssuedDate = DateTime.Today,
                ExcusedFrom = DateTime.Today,
                ExcusedTo = DateTime.Today.AddDays(1),
                Remarks = remarks
            };
    }
}

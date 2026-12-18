using System.ComponentModel.DataAnnotations;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PupCms.Web.Data;
using PupCms.Web.Models;
using PupCms.Web.Services;
using PupCms.Web.ViewModels;

namespace PupCms.Tests;

public class CertificateServiceTests
{
    [Test]
    public void IssueCertificateViewModel_RequiresBothExcusedDates()
    {
        var model = new IssueCertificateViewModel();
        var results = new List<ValidationResult>();

        var isValid = Validator.TryValidateObject(
            model,
            new ValidationContext(model),
            results,
            validateAllProperties: true);

        Assert.IsFalse(isValid);
        Assert.IsTrue(results.Any(result => result.MemberNames.Contains(nameof(model.ExcusedFrom))));
        Assert.IsTrue(results.Any(result => result.MemberNames.Contains(nameof(model.ExcusedTo))));
    }

    [TestCase(-1, false)]
    [TestCase(0, true)]
    [TestCase(1, true)]
    public void IssueCertificateViewModel_ValidatesDatesAgainstToday(int dateOffset, bool expectedValid)
    {
        var today = new DateTime(2026, 12, 13);
        var model = new IssueCertificateViewModel
        {
            ExcusedFrom = today.AddDays(dateOffset),
            ExcusedTo = today.AddDays(dateOffset)
        };
        var results = new List<ValidationResult>();

        var isValid = Validator.TryValidateObject(
            model,
            CreateValidationContext(model, today),
            results,
            validateAllProperties: true);

        Assert.AreEqual(expectedValid, isValid);
        if (!expectedValid)
        {
            Assert.IsTrue(results.Any(result => result.MemberNames.Contains(nameof(model.ExcusedFrom))
                    && result.ErrorMessage == "Excused dates cannot be earlier than today."));
            Assert.IsTrue(results.Any(result => result.MemberNames.Contains(nameof(model.ExcusedTo))
                    && result.ErrorMessage == "Excused dates cannot be earlier than today."));
        }
    }

    [Test]
    public void IssueCertificateViewModel_RejectsExcusedToBeforeExcusedFrom()
    {
        var today = new DateTime(2026, 12, 13);
        var model = new IssueCertificateViewModel
        {
            ExcusedFrom = today.AddDays(1),
            ExcusedTo = today
        };
        var results = new List<ValidationResult>();

        var isValid = Validator.TryValidateObject(
            model,
            CreateValidationContext(model, today),
            results,
            validateAllProperties: true);

        Assert.IsFalse(isValid);
        Assert.IsTrue(results.Any(result => result.MemberNames.Contains(nameof(model.ExcusedTo))
                && result.ErrorMessage!.Contains("cannot be before", StringComparison.Ordinal)));
    }

    [Test]
    public async Task CreateAsync_RejectsPastExcusedDatesEvenWhenModelValidationIsBypassed()
    {
        var today = new DateTime(2026, 12, 13);
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        await using var db = new ApplicationDbContext(options);
        var service = new CertificateService(db, new FixedTimeProvider(today));
        var model = new IssueCertificateViewModel
        {
            ExcusedFrom = today.AddDays(-1),
            ExcusedTo = today
        };

        Assert.That(
            async () => await service.CreateAsync(model, "demo-admin", today),
            Throws.Exception.TypeOf<ArgumentException>().With.Message.StartsWith("Excused dates cannot be earlier than today."));
    }

    [Test]
    public async Task CreateAsync_GeneratesUniqueReferencesAndPrintsOnlyCertificateData()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var today = DateTime.Today;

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
            IdNumber = "2024-12345-MN-0",
            FirstName = "Demo",
            LastName = "Student",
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
            VisitDate = today,
            Complaint = "Demo-only complaint",
            Temperature = 36.8m,
            BloodPressure = "120/80",
            PulseRate = 72,
            Assessment = "Demo-only assessment",
            ActionTaken = "Demo-only action"
        };
        db.Visits.Add(visit);
        await db.SaveChangesAsync();

        var service = new CertificateService(db, new FixedTimeProvider(today));
        var issueForm = await service.GetIssueFormAsync(visit.VisitId);
        Assert.IsNotNull(issueForm);
        Assert.AreEqual("Demo Student", issueForm.PatientName);
        Assert.AreEqual("2024-12345-MN-0", issueForm.IdNumber);

        issueForm.ExcusedFrom = today;
        issueForm.ExcusedTo = today.AddDays(1);
        issueForm.Remarks = "Demo remark";

        var firstId = await service.CreateAsync(issueForm, issuer.Id, today);
        issueForm.Remarks = null;
        var secondId = await service.CreateAsync(issueForm, issuer.Id, today);

        Assert.IsNotNull(firstId);
        Assert.IsNotNull(secondId);
        var certificates = await db.MedicalCertificates
            .OrderBy(certificate => certificate.CertificateId)
            .ToListAsync();
        Assert.AreEqual(2, certificates.Count);
        Assert.AreNotEqual(certificates[0].ReferenceNo, certificates[1].ReferenceNo);
        Assert.That(certificates[0].ReferenceNo, Does.StartWith("PUP-MC-"));
        Assert.AreEqual(today, certificates[0].IssuedDate);

        var printable = await service.GetForPrintAsync(firstId.Value);
        Assert.IsNotNull(printable);
        Assert.AreEqual(patient.PatientId, printable.PatientId);
        Assert.AreEqual(certificates[0].ReferenceNo, printable.ReferenceNo);
        Assert.AreEqual(2, printable.YearLevel);
        Assert.AreEqual("Demo Student", printable.PatientName);
        Assert.AreEqual("2024-12345-MN-0", printable.IdNumber);
        Assert.AreEqual("CCIS", printable.College);
        Assert.AreEqual("BSCS", printable.Program);
        Assert.AreEqual("Demo Clinic Admin", printable.IssuingClinician);
        Assert.AreEqual("Demo remark", printable.Remarks);

        var emptyRemarks = await service.GetForPrintAsync(secondId.Value);
        Assert.IsNotNull(emptyRemarks);
        Assert.AreEqual("None", emptyRemarks.Remarks);
    }

    [Test]
    public void CertificatePdfGenerator_MatchesPrintableCertificateContentAndFileName()
    {
        var certificate = new CertificatePrintViewModel
        {
            ReferenceNo = "PUP-MC-00000001",
            PatientName = "Demo Student",
            YearLevel = 2,
            IdNumber = "2024-12345-MN-0",
            College = "CCIS",
            Program = "BSCS",
            IssuedDate = new DateTime(2026, 12, 12),
            ExcusedFrom = new DateTime(2026, 12, 12),
            ExcusedTo = new DateTime(2026, 12, 13),
            Remarks = "Sample remark",
            IssuingClinician = "Demo Clinic Admin"
        };

        var pdf = CertificatePdfGenerator.Generate(certificate);
        var pdfText = System.Text.Encoding.ASCII.GetString(pdf);

        Assert.That(pdfText, Does.StartWith("%PDF-1.4"));
        Assert.That(pdfText, Does.Contain("/Count 1"));
        Assert.That(pdfText, Does.Contain("Medical certificate"));
        Assert.That(pdfText, Does.Contain("Reference no. PUP-MC-00000001"));
        Assert.That(pdfText, Does.Contain("This is to certify that Demo Student"));
        Assert.That(pdfText, Does.Contain("second-year BSCS student from CCIS"));
        Assert.That(pdfText, Does.Contain("2024-12345-MN-0"));
        Assert.That(pdfText, Does.Contain("was seen at the PUP clinic"));
        Assert.That(pdfText, Does.Contain("excused from classes December 12"));
        Assert.That(pdfText, Does.Contain("December 13, 2026"));
        Assert.That(pdfText, Does.Contain("Remarks:"));
        Assert.That(pdfText, Does.Contain("Sample remark"));
        Assert.That(pdfText, Does.Contain("Issued on Dec 12, 2026"));
        Assert.That(pdfText, Does.Contain("Demo Clinic Admin"));
        Assert.That(pdfText, Does.Contain("Issuing clinician"));
        Assert.That(pdfText, Does.Contain("This certificate does not state a diagnosis."));
        Assert.That(pdfText, Does.Not.Contain("Assessment"));
        Assert.That(pdfText, Does.Not.Contain("Demo-only complaint"));
        Assert.AreEqual("Medical-Certificate-PUP-MC-00000001.pdf", CertificatePdfGenerator.CreateFileName(certificate));

        var propertyNames = typeof(CertificatePrintViewModel)
            .GetProperties()
            .Select(property => property.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.IsFalse(propertyNames.Any(name => name.Contains("Assessment", StringComparison.OrdinalIgnoreCase)));
        Assert.IsFalse(propertyNames.Any(name => name.Contains("Diagnosis", StringComparison.OrdinalIgnoreCase)));
        Assert.IsFalse(propertyNames.Any(name => name.Contains("Visit", StringComparison.OrdinalIgnoreCase)));

        certificate.Remarks = new string('x', 2000);
        var maximumLengthPdf = System.Text.Encoding.ASCII.GetString(
            CertificatePdfGenerator.Generate(certificate));
        var lowestTextPosition = System.Text.RegularExpressions.Regex.Matches(
                maximumLengthPdf,
                @"\b78 (-?\d+(?:\.\d+)?) Td \(")
            .Select(match => float.Parse(
                match.Groups[1].Value,
                System.Globalization.CultureInfo.InvariantCulture))
            .Min();
        Assert.That(maximumLengthPdf, Does.Contain("/Count 1"));
        Assert.IsTrue(lowestTextPosition >= 95, "The last field must remain inside the certificate card.");
    }

    private static ValidationContext CreateValidationContext(IssueCertificateViewModel model, DateTime today) =>
        new(model, new TimeProviderServiceProvider(new FixedTimeProvider(today)), null);

    private sealed class FixedTimeProvider(DateTime localDate) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() =>
            new(DateTime.SpecifyKind(localDate.Date, DateTimeKind.Utc));
    }

    private sealed class TimeProviderServiceProvider(TimeProvider timeProvider) : IServiceProvider
    {
        public object? GetService(Type serviceType) =>
            serviceType == typeof(TimeProvider) ? timeProvider : null;
    }
}

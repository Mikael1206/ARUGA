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
    [Fact]
    public void IssueCertificateViewModel_RequiresBothExcusedDates()
    {
        var model = new IssueCertificateViewModel();
        var results = new List<ValidationResult>();

        var isValid = Validator.TryValidateObject(
            model,
            new ValidationContext(model),
            results,
            validateAllProperties: true);

        Assert.False(isValid);
        Assert.Contains(results, result => result.MemberNames.Contains(nameof(model.ExcusedFrom)));
        Assert.Contains(results, result => result.MemberNames.Contains(nameof(model.ExcusedTo)));
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(1, true)]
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

        Assert.Equal(expectedValid, isValid);
        if (!expectedValid)
        {
            Assert.Contains(
                results,
                result => result.MemberNames.Contains(nameof(model.ExcusedFrom))
                    && result.ErrorMessage == "Excused dates cannot be earlier than today.");
            Assert.Contains(
                results,
                result => result.MemberNames.Contains(nameof(model.ExcusedTo))
                    && result.ErrorMessage == "Excused dates cannot be earlier than today.");
        }
    }

    [Fact]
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

        Assert.False(isValid);
        Assert.Contains(
            results,
            result => result.MemberNames.Contains(nameof(model.ExcusedTo))
                && result.ErrorMessage!.Contains("cannot be before", StringComparison.Ordinal));
    }

    [Fact]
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

        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreateAsync(model, "demo-admin", today));

        Assert.StartsWith(
            "Excused dates cannot be earlier than today.",
            exception.Message,
            StringComparison.Ordinal);
    }

    [Fact]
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
        Assert.NotNull(issueForm);
        Assert.Equal("Demo Student", issueForm.PatientName);
        Assert.Equal("2024-12345-MN-0", issueForm.IdNumber);

        issueForm.ExcusedFrom = today;
        issueForm.ExcusedTo = today.AddDays(1);
        issueForm.Remarks = "Demo remark";

        var firstId = await service.CreateAsync(issueForm, issuer.Id, today);
        issueForm.Remarks = null;
        var secondId = await service.CreateAsync(issueForm, issuer.Id, today);

        Assert.NotNull(firstId);
        Assert.NotNull(secondId);
        var certificates = await db.MedicalCertificates
            .OrderBy(certificate => certificate.CertificateId)
            .ToListAsync();
        Assert.Equal(2, certificates.Count);
        Assert.NotEqual(certificates[0].ReferenceNo, certificates[1].ReferenceNo);
        Assert.StartsWith("PUP-MC-", certificates[0].ReferenceNo, StringComparison.Ordinal);
        Assert.Equal(today, certificates[0].IssuedDate);

        var printable = await service.GetForPrintAsync(firstId.Value);
        Assert.NotNull(printable);
        Assert.Equal(patient.PatientId, printable.PatientId);
        Assert.Equal(certificates[0].ReferenceNo, printable.ReferenceNo);
        Assert.Equal(2, printable.YearLevel);
        Assert.Equal("Demo Student", printable.PatientName);
        Assert.Equal("2024-12345-MN-0", printable.IdNumber);
        Assert.Equal("CCIS", printable.College);
        Assert.Equal("BSCS", printable.Program);
        Assert.Equal("Demo Clinic Admin", printable.IssuingClinician);
        Assert.Equal("Demo remark", printable.Remarks);

        var emptyRemarks = await service.GetForPrintAsync(secondId.Value);
        Assert.NotNull(emptyRemarks);
        Assert.Equal("None", emptyRemarks.Remarks);
    }

    [Fact]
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

        Assert.StartsWith("%PDF-1.4", pdfText, StringComparison.Ordinal);
        Assert.Contains("/Count 1", pdfText, StringComparison.Ordinal);
        Assert.Contains("Medical certificate", pdfText, StringComparison.Ordinal);
        Assert.Contains("Reference Number", pdfText, StringComparison.Ordinal);
        Assert.Contains("PUP-MC-00000001", pdfText, StringComparison.Ordinal);
        Assert.Contains("Demo Student", pdfText, StringComparison.Ordinal);
        Assert.Contains("Year Level", pdfText, StringComparison.Ordinal);
        Assert.Contains("ID number", pdfText, StringComparison.Ordinal);
        Assert.Contains("Remarks", pdfText, StringComparison.Ordinal);
        Assert.Contains("Dec 12, 2026", pdfText, StringComparison.Ordinal);
        Assert.Contains("Dec 13, 2026", pdfText, StringComparison.Ordinal);
        Assert.Contains("Excused From", pdfText, StringComparison.Ordinal);
        Assert.Contains("Excused To", pdfText, StringComparison.Ordinal);
        Assert.DoesNotContain("Assessment", pdfText, StringComparison.Ordinal);
        Assert.DoesNotContain("Demo-only complaint", pdfText, StringComparison.Ordinal);
        Assert.Equal(
            "Medical-Certificate-PUP-MC-00000001.pdf",
            CertificatePdfGenerator.CreateFileName(certificate));

        var propertyNames = typeof(CertificatePrintViewModel)
            .GetProperties()
            .Select(property => property.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain(propertyNames, name => name.Contains("Assessment", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(propertyNames, name => name.Contains("Diagnosis", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(propertyNames, name => name.Contains("Visit", StringComparison.OrdinalIgnoreCase));

        certificate.Remarks = new string('x', 2000);
        var maximumLengthPdf = System.Text.Encoding.ASCII.GetString(
            CertificatePdfGenerator.Generate(certificate));
        var lowestTextPosition = System.Text.RegularExpressions.Regex.Matches(
                maximumLengthPdf,
                @"\b205 (\d+(?:\.\d+)?) Td \(")
            .Select(match => float.Parse(
                match.Groups[1].Value,
                System.Globalization.CultureInfo.InvariantCulture))
            .Min();
        Assert.Contains("/Count 1", maximumLengthPdf, StringComparison.Ordinal);
        Assert.True(lowestTextPosition >= 95, "The last field must remain inside the certificate card.");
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

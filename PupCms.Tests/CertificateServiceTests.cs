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

    [Fact]
    public void IssueCertificateViewModel_RejectsExcusedToBeforeExcusedFrom()
    {
        var model = new IssueCertificateViewModel
        {
            ExcusedFrom = DateTime.Today,
            ExcusedTo = DateTime.Today.AddDays(-1)
        };
        var results = new List<ValidationResult>();

        var isValid = Validator.TryValidateObject(
            model,
            new ValidationContext(model),
            results,
            validateAllProperties: true);

        Assert.False(isValid);
        Assert.Contains(
            results,
            result => result.MemberNames.Contains(nameof(model.ExcusedTo))
                && result.ErrorMessage!.Contains("cannot be before", StringComparison.Ordinal));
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
            VisitDate = DateTime.Today,
            Complaint = "Demo-only complaint",
            Temperature = 36.8m,
            BloodPressure = "120/80",
            PulseRate = 72,
            Assessment = "Demo-only assessment",
            ActionTaken = "Demo-only action"
        };
        db.Visits.Add(visit);
        await db.SaveChangesAsync();

        var service = new CertificateService(db);
        var issueForm = await service.GetIssueFormAsync(visit.VisitId);
        Assert.NotNull(issueForm);
        Assert.Equal("Demo Student", issueForm.PatientName);
        Assert.Equal("2024-12345-MN-0", issueForm.IdNumber);

        issueForm.ExcusedFrom = DateTime.Today;
        issueForm.ExcusedTo = DateTime.Today.AddDays(1);
        issueForm.Remarks = "Demo remark";

        var firstId = await service.CreateAsync(issueForm, issuer.Id, DateTime.Today);
        var secondId = await service.CreateAsync(issueForm, issuer.Id, DateTime.Today);

        Assert.NotNull(firstId);
        Assert.NotNull(secondId);
        var certificates = await db.MedicalCertificates
            .OrderBy(certificate => certificate.CertificateId)
            .ToListAsync();
        Assert.Equal(2, certificates.Count);
        Assert.NotEqual(certificates[0].ReferenceNo, certificates[1].ReferenceNo);
        Assert.StartsWith("PUP-MC-", certificates[0].ReferenceNo, StringComparison.Ordinal);
        Assert.Equal(DateTime.Today, certificates[0].IssuedDate);

        var printable = await service.GetForPrintAsync(firstId.Value);
        Assert.NotNull(printable);
        Assert.Equal("Demo Student", printable.PatientName);
        Assert.Equal("Demo Clinic Admin", printable.IssuingClinician);
        Assert.Equal("Demo remark", printable.Remarks);
    }

    [Fact]
    public void CertificatePdfGenerator_MatchesPrintableCertificateContentAndFileName()
    {
        var certificate = new CertificatePrintViewModel
        {
            ReferenceNo = "PUP-MC-00000001",
            PatientName = "Demo Student",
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
        Assert.Contains("This is to certify that", pdfText, StringComparison.Ordinal);
        Assert.Contains("Demo Student", pdfText, StringComparison.Ordinal);
        Assert.Contains("Excused from December 12, 2026", pdfText, StringComparison.Ordinal);
        Assert.Contains("Remarks Sample remark", pdfText, StringComparison.Ordinal);
        Assert.DoesNotContain("Assessment", pdfText, StringComparison.Ordinal);
        Assert.Equal(
            "PUP-MC-00000001_Demo_Student.pdf",
            CertificatePdfGenerator.CreateFileName(certificate));
    }
}

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PupCms.Web.Data;
using PupCms.Web.Helpers;
using PupCms.Web.Models;
using PupCms.Web.Models.Enums;
using PupCms.Web.Services;

namespace PupCms.Tests;

public class PatientHistoryServiceTests
{
    [Test]
    public async Task GetPatientHistoryAsync_ReturnsRecordsInRequestedOrder()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var patient = CreatePatient();
        var clinician = CreateClinician();
        db.Patients.Add(patient);
        db.Users.Add(clinician);
        await db.SaveChangesAsync();

        var olderVisit = CreateVisit(patient.PatientId, clinician.Id, new DateTime(2026, 1, 1));
        var newerVisit = CreateVisit(patient.PatientId, clinician.Id, new DateTime(2026, 2, 1));
        db.Visits.AddRange(olderVisit, newerVisit);
        await db.SaveChangesAsync();

        var laterFollowUp = CreateFollowUp(patient.PatientId, newerVisit.VisitId, clinician.Id, new DateTime(2026, 2, 10));
        var earlierFollowUp = CreateFollowUp(patient.PatientId, olderVisit.VisitId, clinician.Id, new DateTime(2026, 1, 10));
        laterFollowUp.PreviousFollowUp = earlierFollowUp;
        db.FollowUps.AddRange(laterFollowUp, earlierFollowUp);

        var olderCertificate = CreateCertificate(patient.PatientId, olderVisit.VisitId, clinician.Id, new DateTime(2026, 1, 2), "CERT-OLD");
        var newerCertificate = CreateCertificate(patient.PatientId, newerVisit.VisitId, clinician.Id, new DateTime(2026, 2, 2), "CERT-NEW");
        db.MedicalCertificates.AddRange(olderCertificate, newerCertificate);
        await db.SaveChangesAsync();

        var service = new PatientService(db);
        var result = await service.GetPatientHistoryAsync(patient.PatientId);

        Assert.IsNotNull(result);
        Assert.AreEqual("Test Student", result.FullName);
        Assert.AreEqual(new[] { newerVisit.VisitId, olderVisit.VisitId }, result.Visits.Select(visit => visit.VisitId));
        Assert.AreEqual(new[] { earlierFollowUp.FollowUpId, laterFollowUp.FollowUpId }, result.FollowUps.Select(followUp => followUp.FollowUpId));
        Assert.AreEqual(newerVisit.VisitDate, result.FollowUps[1].VisitDate);
        Assert.AreEqual(earlierFollowUp.ScheduledDate, result.FollowUps[1].PreviousFollowUpScheduledDate);
        Assert.AreEqual(new[] { newerCertificate.CertificateId, olderCertificate.CertificateId }, result.Certificates.Select(certificate => certificate.CertificateId));
    }

    [Test]
    public void DisplayFormatters_FormatsDatesAndFollowUpOutcomes()
    {
        Assert.AreEqual("Dec 4, 2026", DisplayFormatters.FormatDate(new DateTime(2026, 12, 4)));
        Assert.AreEqual("-", DisplayFormatters.FormatOutcome(FollowUpOutcome.NotSet));
        Assert.AreEqual("Recovered", DisplayFormatters.FormatOutcome(FollowUpOutcome.Recovered));
        Assert.AreEqual("Needs another follow-up", DisplayFormatters.FormatOutcome(FollowUpOutcome.NeedsAnotherFollowUp));
    }

    [Test]
    public async Task GetPatientHistoryAsync_ReturnsEmptyListsWhenPatientHasNoRecords()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var patient = CreatePatient();
        db.Patients.Add(patient);
        await db.SaveChangesAsync();

        var service = new PatientService(db);
        var result = await service.GetPatientHistoryAsync(patient.PatientId);

        Assert.IsNotNull(result);
        Assert.That(result.Visits, Is.Empty);
        Assert.That(result.FollowUps, Is.Empty);
        Assert.That(result.Certificates, Is.Empty);
    }

    [Test]
    public async Task GetPatientHistoryAsync_ReturnsNullWhenPatientDoesNotExist()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var service = new PatientService(db);

        var result = await service.GetPatientHistoryAsync(999);

        Assert.IsNull(result);
    }

    private static ApplicationDbContext CreateDb(SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;
        return new ApplicationDbContext(options);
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

    private static ApplicationUser CreateClinician()
    {
        return new ApplicationUser
        {
            Id = "clinician-1",
            UserName = "clinician@pupcms.demo",
            Email = "clinician@pupcms.demo",
            EmailConfirmed = true,
            FullName = "Demo Clinician",
            IsApproved = true
        };
    }

    private static Visit CreateVisit(int patientId, string clinicianId, DateTime visitDate)
    {
        return new Visit
        {
            PatientId = patientId,
            ClinicianId = clinicianId,
            VisitDate = visitDate,
            Complaint = "Headache",
            Temperature = 36.8m,
            BloodPressure = "120/80",
            PulseRate = 72,
            Assessment = "Assessment",
            ActionTaken = "Action"
        };
    }

    private static FollowUp CreateFollowUp(int patientId, int visitId, string clinicianId, DateTime scheduledDate)
    {
        return new FollowUp
        {
            PatientId = patientId,
            VisitId = visitId,
            AssignedClinicianId = clinicianId,
            ScheduledDate = scheduledDate,
            Reason = "Review",
            Instructions = "Return for review",
            Status = FollowUpStatus.Scheduled
        };
    }

    private static MedicalCertificate CreateCertificate(
        int patientId,
        int visitId,
        string clinicianId,
        DateTime issuedDate,
        string referenceNo)
    {
        return new MedicalCertificate
        {
            PatientId = patientId,
            VisitId = visitId,
            IssuedById = clinicianId,
            ReferenceNo = referenceNo,
            IssuedDate = issuedDate,
            ExcusedFrom = issuedDate,
            ExcusedTo = issuedDate.AddDays(1)
        };
    }
}

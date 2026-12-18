using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PupCms.Web.Data;
using PupCms.Web.Models;
using PupCms.Web.Models.Enums;
using PupCms.Web.Services;
using PupCms.Web.ViewModels;

namespace PupCms.Tests;

public class VisitServiceTests
{
    [Test]
    public async Task CreateAsync_CreatesVisitForSelectedPatientAndClinician()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var patient = CreatePatient();
        var clinician = new ApplicationUser
        {
            Id = "clinician-1",
            UserName = "clinician@pupcms.demo",
            Email = "clinician@pupcms.demo",
            EmailConfirmed = true,
            FullName = "Demo Clinician",
            IsApproved = true,
            CreatedAt = DateTime.UtcNow
        };
        db.Patients.Add(patient);
        db.Users.Add(clinician);
        await db.SaveChangesAsync();

        var service = new VisitService(db, new MedicineService(db));
        var result = await service.CreateAsync(new VisitCreateViewModel
        {
            PatientId = patient.PatientId,
            VisitDate = DateTime.Today,
            Complaint = "Headache",
            Temperature = 36.8m,
            BloodPressure = "120/80",
            PulseRate = 72,
            Assessment = "Minor headache",
            ActionTaken = "Provided rest and hydration advice"
        }, clinician.Id);

        Assert.IsTrue(result.Succeeded);
        Assert.AreEqual(patient.PatientId, result.PatientId);
        Assert.IsNotNull(result.VisitId);
        Assert.AreEqual(1, await db.Visits.CountAsync());
        Assert.IsTrue(await db.Visits.AnyAsync(visit => visit.VisitId == result.VisitId));
    }

    [Test]
    public async Task DeleteAsync_BlocksVisitWithFollowUp()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var patient = CreatePatient();
        var clinician = new ApplicationUser
        {
            Id = "clinician-2",
            UserName = "clinician2@pupcms.demo",
            Email = "clinician2@pupcms.demo",
            EmailConfirmed = true,
            FullName = "Demo Clinician",
            IsApproved = true,
            CreatedAt = DateTime.UtcNow
        };
        db.Patients.Add(patient);
        db.Users.Add(clinician);
        await db.SaveChangesAsync();

        var visit = new Visit
        {
            PatientId = patient.PatientId,
            ClinicianId = clinician.Id,
            VisitDate = DateTime.UtcNow,
            Complaint = "Follow-up needed",
            Temperature = 37m,
            BloodPressure = "118/78",
            PulseRate = 74,
            Assessment = "Assessment",
            ActionTaken = "Action"
        };
        db.Visits.Add(visit);
        await db.SaveChangesAsync();

        db.FollowUps.Add(new FollowUp
        {
            VisitId = visit.VisitId,
            PatientId = patient.PatientId,
            AssignedClinicianId = clinician.Id,
            ScheduledDate = DateTime.UtcNow.AddDays(7),
            Reason = "Monitor symptoms",
            Instructions = "Return for review",
            Status = FollowUpStatus.Scheduled
        });
        await db.SaveChangesAsync();

        var service = new VisitService(db, new MedicineService(db));
        var result = await service.DeleteAsync(visit.VisitId);

        Assert.IsFalse(result.Succeeded);
        Assert.That(result.ErrorMessage, Does.Contain("follow-ups").IgnoreCase);
        Assert.IsTrue(await db.Visits.AnyAsync(candidate => candidate.VisitId == visit.VisitId));
    }

    [Test]
    public async Task CreateAsync_WhenDispensingExceedsStock_SavesNeitherVisitNorStockChange()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var patient = CreatePatient();
        var clinician = CreateClinician("clinician-create");
        var medicine = CreateMedicine(2);
        db.Patients.Add(patient);
        db.Users.AddRange(clinician);
        db.Medicines.Add(medicine);
        await db.SaveChangesAsync();

        var service = new VisitService(db, new MedicineService(db));
        var result = await service.CreateAsync(new VisitCreateViewModel
        {
            PatientId = patient.PatientId,
            VisitDate = DateTime.Today,
            Complaint = "Headache",
            Temperature = 36.8m,
            BloodPressure = "120/80",
            PulseRate = 72,
            Assessment = "Minor headache",
            ActionTaken = "Provided rest and hydration advice",
            DispensedMedicines =
            [
                new DispensedMedicineViewModel
                {
                    MedicineId = medicine.MedicineId,
                    Quantity = 3
                }
            ]
        }, clinician.Id);

        Assert.IsFalse(result.Succeeded);
        NunitHelpers.Single(result.FieldErrors!);
        Assert.AreEqual(0, await db.Visits.CountAsync());
        Assert.AreEqual(2, await db.Medicines
            .Where(item => item.MedicineId == medicine.MedicineId)
            .Select(item => item.StockQuantity)
            .SingleAsync());
        Assert.That(await db.MedicineDispensed.ToListAsync(), Is.Empty);
    }

    [Test]
    public async Task UpdateAsync_ChangesOnlyDispensingDifference()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var patient = CreatePatient();
        var clinician = CreateClinician("clinician-edit");
        var medicine = CreateMedicine(8);
        db.Patients.Add(patient);
        db.Users.Add(clinician);
        db.Medicines.Add(medicine);
        await db.SaveChangesAsync();

        var visit = CreateVisit(patient.PatientId, clinician.Id);
        db.Visits.Add(visit);
        await db.SaveChangesAsync();
        db.MedicineDispensed.Add(new MedicineDispensed
        {
            VisitId = visit.VisitId,
            MedicineId = medicine.MedicineId,
            Quantity = 2
        });
        await db.SaveChangesAsync();

        var service = new VisitService(db, new MedicineService(db));
        var editModel = await service.GetVisitForEditAsync(visit.VisitId);
        Assert.IsNotNull(editModel);
        Assert.AreEqual(2, editModel.DispensedMedicines.Single().Quantity);
        editModel.DispensedMedicines.Single().Quantity = 5;

        var increaseResult = await service.UpdateAsync(editModel);

        Assert.IsTrue(increaseResult.Succeeded);
        Assert.AreEqual(5, await ReadStockAsync(db, medicine.MedicineId));
        Assert.AreEqual(5, await ReadDispensedQuantityAsync(db, visit.VisitId, medicine.MedicineId));

        var unchangedResult = await service.UpdateAsync(CreateEditModel(visit, medicine, 5));

        Assert.IsTrue(unchangedResult.Succeeded);
        Assert.AreEqual(5, await ReadStockAsync(db, medicine.MedicineId));

        var decreaseResult = await service.UpdateAsync(CreateEditModel(visit, medicine, 2));

        Assert.IsTrue(decreaseResult.Succeeded);
        Assert.AreEqual(8, await ReadStockAsync(db, medicine.MedicineId));
        Assert.AreEqual(2, await ReadDispensedQuantityAsync(db, visit.VisitId, medicine.MedicineId));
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

    private static ApplicationUser CreateClinician(string id) =>
        new()
        {
            Id = id,
            UserName = $"{id}@pupcms.demo",
            Email = $"{id}@pupcms.demo",
            EmailConfirmed = true,
            FullName = "Demo Clinician",
            IsApproved = true,
            CreatedAt = DateTime.UtcNow
        };

    private static Medicine CreateMedicine(int stockQuantity) =>
        new()
        {
            Name = "Demo medicine",
            Unit = "tablet",
            StockQuantity = stockQuantity,
            ReorderLevel = 2,
            ExpiryDate = DateTime.Today.AddDays(60)
        };

    private static Visit CreateVisit(int patientId, string clinicianId) =>
        new()
        {
            PatientId = patientId,
            ClinicianId = clinicianId,
            VisitDate = DateTime.Today,
            Complaint = "Test complaint",
            Temperature = 36.8m,
            BloodPressure = "120/80",
            PulseRate = 72,
            Assessment = "Test assessment",
            ActionTaken = "Test action"
        };

    private static VisitEditViewModel CreateEditModel(Visit visit, Medicine medicine, int quantity) =>
        new()
        {
            VisitId = visit.VisitId,
            PatientId = visit.PatientId,
            VisitDate = visit.VisitDate,
            Complaint = visit.Complaint,
            Temperature = visit.Temperature,
            BloodPressure = visit.BloodPressure,
            PulseRate = visit.PulseRate,
            Assessment = visit.Assessment,
            ActionTaken = visit.ActionTaken,
            DispensedMedicines =
            [
                new DispensedMedicineViewModel
                {
                    MedicineId = medicine.MedicineId,
                    Quantity = quantity
                }
            ]
        };

    private static Task<int> ReadStockAsync(ApplicationDbContext db, int medicineId) =>
        db.Medicines
            .Where(item => item.MedicineId == medicineId)
            .Select(item => item.StockQuantity)
            .SingleAsync();

    private static Task<int> ReadDispensedQuantityAsync(
        ApplicationDbContext db,
        int visitId,
        int medicineId) =>
        db.MedicineDispensed
            .Where(item => item.VisitId == visitId && item.MedicineId == medicineId)
            .SumAsync(item => item.Quantity);
}

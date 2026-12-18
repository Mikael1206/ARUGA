using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PupCms.Web.Data;
using PupCms.Web.Models;
using PupCms.Web.Services;
using PupCms.Web.ViewModels;

namespace PupCms.Tests;

public class MedicineServiceTests
{
    [Test]
    public async Task CreateAsync_WithValidMedicine_SavesIt()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var service = new MedicineService(db);
        var result = await service.CreateAsync(CreateForm());

        Assert.IsTrue(result.Succeeded);
        Assert.AreEqual("Demo medicine", result.MedicineName);
        var savedMedicine = await db.Medicines.SingleAsync();
        Assert.AreEqual("Tablet", savedMedicine.Unit);
        Assert.AreEqual(20, savedMedicine.StockQuantity);
        Assert.AreEqual(5, savedMedicine.ReorderLevel);
    }

    [Test]
    public async Task DeleteAsync_WithDispensedRows_IsBlocked()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var patient = new Patient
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
        var clinician = new ApplicationUser
        {
            Id = "clinician-test",
            UserName = "clinician@test.demo",
            Email = "clinician@test.demo",
            EmailConfirmed = true,
            FullName = "Test Clinician",
            IsApproved = true,
            CreatedAt = DateTime.UtcNow
        };
        db.Patients.Add(patient);
        db.Users.Add(clinician);
        var medicine = new Medicine
        {
            Name = "Demo medicine",
            Unit = "Tablet",
            StockQuantity = 20,
            ReorderLevel = 5,
            ExpiryDate = DateTime.Today.AddDays(60)
        };
        db.Medicines.Add(medicine);
        await db.SaveChangesAsync();

        var visit = new Visit
        {
            PatientId = patient.PatientId,
            ClinicianId = clinician.Id,
            VisitDate = DateTime.Today,
            Complaint = "Test complaint",
            Temperature = 36.8m,
            BloodPressure = "120/80",
            PulseRate = 72,
            Assessment = "Test assessment",
            ActionTaken = "Test action"
        };
        db.Visits.Add(visit);
        await db.SaveChangesAsync();
        db.MedicineDispensed.Add(new MedicineDispensed
        {
            VisitId = visit.VisitId,
            MedicineId = medicine.MedicineId,
            Quantity = 1
        });
        await db.SaveChangesAsync();

        var result = await new MedicineService(db).DeleteAsync(medicine.MedicineId);

        Assert.IsFalse(result.Succeeded);
        Assert.AreEqual("Demo medicine cannot be deleted because it was given in a visit.", result.ErrorMessage);
        Assert.IsTrue(await db.Medicines.AnyAsync(candidate => candidate.MedicineId == medicine.MedicineId));
    }

    [Test]
    public async Task UpdateAsync_WithPastExpiryDate_IsRejected()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var medicine = new Medicine
        {
            Name = "Existing medicine",
            Unit = "Bottle",
            StockQuantity = 10,
            ReorderLevel = 3,
            ExpiryDate = DateTime.Today.AddDays(30)
        };
        db.Medicines.Add(medicine);
        await db.SaveChangesAsync();

        var form = CreateForm();
        form.MedicineId = medicine.MedicineId;
        form.Name = "Changed medicine";
        form.ExpiryDate = DateTime.Today.AddDays(-1);

        var result = await new MedicineService(db).UpdateAsync(form);

        Assert.IsFalse(result.Succeeded);
        await db.Entry(medicine).ReloadAsync();
        Assert.AreEqual("Existing medicine", medicine.Name);
        Assert.AreEqual(DateTime.Today.AddDays(30), medicine.ExpiryDate);
    }

    [Test]
    public async Task SaveDispensedMedicinesAsync_DeductsStockByDispensedQuantity()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var visitId = await CreateVisitAsync(db);
        var medicine = await AddMedicineAsync(db, 10);

        var result = await new MedicineService(db).SaveDispensedMedicinesAsync(
            visitId,
            [new DispensedMedicineViewModel { MedicineId = medicine.MedicineId, Quantity = 4 }]);

        Assert.IsTrue(result.Succeeded);
        Assert.AreEqual(6, await db.Medicines
            .Where(item => item.MedicineId == medicine.MedicineId)
            .Select(item => item.StockQuantity)
            .SingleAsync());
    }

    [Test]
    public async Task SaveDispensedMedicinesAsync_WhenQuantityEqualsStock_LeavesZero()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var visitId = await CreateVisitAsync(db);
        var medicine = await AddMedicineAsync(db, 4);

        var result = await new MedicineService(db).SaveDispensedMedicinesAsync(
            visitId,
            [new DispensedMedicineViewModel { MedicineId = medicine.MedicineId, Quantity = 4 }]);

        Assert.IsTrue(result.Succeeded);
        Assert.AreEqual(0, await db.Medicines
            .Where(item => item.MedicineId == medicine.MedicineId)
            .Select(item => item.StockQuantity)
            .SingleAsync());
    }

    [Test]
    public async Task SaveDispensedMedicinesAsync_WhenQuantityExceedsStock_LeavesStockUnchanged()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var visitId = await CreateVisitAsync(db);
        var medicine = await AddMedicineAsync(db, 3);

        var result = await new MedicineService(db).SaveDispensedMedicinesAsync(
            visitId,
            [new DispensedMedicineViewModel { MedicineId = medicine.MedicineId, Quantity = 4 }]);

        Assert.IsFalse(result.Succeeded);
        Assert.AreEqual("Only 3 tablet of Demo medicine left in stock.", result.Errors.Single().Message);
        Assert.AreEqual(3, await db.Medicines
            .Where(item => item.MedicineId == medicine.MedicineId)
            .Select(item => item.StockQuantity)
            .SingleAsync());
        Assert.That(await db.MedicineDispensed.ToListAsync(), Is.Empty);
    }

    [Test]
    public async Task SaveDispensedMedicinesAsync_AddsDuplicateMedicineRowsBeforeDeductingStock()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var visitId = await CreateVisitAsync(db);
        var medicine = await AddMedicineAsync(db, 10);

        var result = await new MedicineService(db).SaveDispensedMedicinesAsync(
            visitId,
            [
                new DispensedMedicineViewModel { MedicineId = medicine.MedicineId, Quantity = 2 },
                new DispensedMedicineViewModel { MedicineId = medicine.MedicineId, Quantity = 3 }
            ]);

        Assert.IsTrue(result.Succeeded);
        Assert.AreEqual(5, await db.Medicines
            .Where(item => item.MedicineId == medicine.MedicineId)
            .Select(item => item.StockQuantity)
            .SingleAsync());
        Assert.AreEqual(new[] { 2, 3 }, await db.MedicineDispensed
                .OrderBy(item => item.DispensedId)
                .Select(item => item.Quantity)
                .ToArrayAsync());
    }

    [Test]
    public async Task SaveDispensedMedicinesAsync_RejectsExpiredMedicine()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var visitId = await CreateVisitAsync(db);
        var medicine = await AddMedicineAsync(db, 10, DateTime.Today.AddDays(-1));

        var result = await new MedicineService(db).SaveDispensedMedicinesAsync(
            visitId,
            [new DispensedMedicineViewModel { MedicineId = medicine.MedicineId, Quantity = 1 }]);

        Assert.IsFalse(result.Succeeded);
        Assert.AreEqual("Demo medicine is expired and cannot be given.", result.Errors.Single().Message);
        Assert.AreEqual(10, await db.Medicines
            .Where(item => item.MedicineId == medicine.MedicineId)
            .Select(item => item.StockQuantity)
            .SingleAsync());
    }

    [Test]
    public async Task GetLowStockAsync_IncludesAtReorderLevelAndExcludesAboveIt()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        db.Medicines.AddRange(
            CreateAlertMedicine("At reorder level", 5, 5, new DateTime(2026, 8, 1)),
            CreateAlertMedicine("Below reorder level", 2, 5, new DateTime(2026, 8, 1)),
            CreateAlertMedicine("Above reorder level", 6, 5, new DateTime(2026, 8, 1)));
        await db.SaveChangesAsync();

        var service = new MedicineService(db);
        var lowStock = await service.GetLowStockAsync();

        Assert.AreEqual(new[] { "Below reorder level", "At reorder level" }, lowStock.Select(medicine => medicine.Name));
        Assert.AreEqual(2, await service.GetLowStockCountAsync());
    }

    [Test]
    public async Task GetExpiringSoonAsync_IncludesExpiredAndThirtyDayBoundaryOnly()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var asOfDate = new DateTime(2026, 4, 15);
        db.Medicines.AddRange(
            CreateAlertMedicine("Exactly 30 days", 10, 2, asOfDate.AddDays(30)),
            CreateAlertMedicine("31 days", 10, 2, asOfDate.AddDays(31)),
            CreateAlertMedicine("Already expired", 10, 2, asOfDate.AddDays(-1)));
        await db.SaveChangesAsync();

        var expiringSoon = await new MedicineService(db).GetExpiringSoonAsync(asOfDate);

        Assert.AreEqual(new[] { "Already expired", "Exactly 30 days" }, expiringSoon.Select(medicine => medicine.Name));
        Assert.AreEqual("Expired", expiringSoon[0].Status);
    }

    private static MedicineFormViewModel CreateForm() =>
        new()
        {
            Name = "Demo medicine",
            Unit = "Tablet",
            StockQuantity = 20,
            ReorderLevel = 5,
            ExpiryDate = DateTime.Today.AddDays(60)
        };

    private static Medicine CreateAlertMedicine(
        string name,
        int stockQuantity,
        int reorderLevel,
        DateTime expiryDate) =>
        new()
        {
            Name = name,
            Unit = "tablet",
            StockQuantity = stockQuantity,
            ReorderLevel = reorderLevel,
            ExpiryDate = expiryDate
        };

    private static async Task<Medicine> AddMedicineAsync(
        ApplicationDbContext db,
        int stockQuantity,
        DateTime? expiryDate = null)
    {
        var medicine = new Medicine
        {
            Name = "Demo medicine",
            Unit = "tablet",
            StockQuantity = stockQuantity,
            ReorderLevel = 2,
            ExpiryDate = expiryDate ?? DateTime.Today.AddDays(60)
        };
        db.Medicines.Add(medicine);
        await db.SaveChangesAsync();
        return medicine;
    }

    private static async Task<int> CreateVisitAsync(ApplicationDbContext db)
    {
        var patient = new Patient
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
        var clinician = new ApplicationUser
        {
            Id = "clinician-test",
            UserName = "clinician@test.demo",
            Email = "clinician@test.demo",
            EmailConfirmed = true,
            FullName = "Test Clinician",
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
            VisitDate = DateTime.Today,
            Complaint = "Test complaint",
            Temperature = 36.8m,
            BloodPressure = "120/80",
            PulseRate = 72,
            Assessment = "Test assessment",
            ActionTaken = "Test action"
        };
        db.Visits.Add(visit);
        await db.SaveChangesAsync();
        return visit.VisitId;
    }

    private static ApplicationDbContext CreateDb(SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;
        return new ApplicationDbContext(options);
    }
}

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PupCms.Web.Data;
using PupCms.Web.Models;
using PupCms.Web.Services;
using PupCms.Web.ViewModels;

namespace PupCms.Tests;

public class MedicineServiceTests
{
    [Fact]
    public async Task CreateAsync_WithValidMedicine_SavesIt()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var service = new MedicineService(db);
        var result = await service.CreateAsync(CreateForm());

        Assert.True(result.Succeeded);
        Assert.Equal("Demo medicine", result.MedicineName);
        var savedMedicine = await db.Medicines.SingleAsync();
        Assert.Equal("Tablet", savedMedicine.Unit);
        Assert.Equal(20, savedMedicine.StockQuantity);
        Assert.Equal(5, savedMedicine.ReorderLevel);
    }

    [Fact]
    public async Task DeleteAsync_WithDispensedRows_IsBlocked()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateDb(connection);
        await db.Database.EnsureCreatedAsync();

        var patient = new Patient
        {
            IdNumber = "TEST-STUDENT-001",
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

        Assert.False(result.Succeeded);
        Assert.Equal("Demo medicine cannot be deleted because it was given in a visit.", result.ErrorMessage);
        Assert.True(await db.Medicines.AnyAsync(candidate => candidate.MedicineId == medicine.MedicineId));
    }

    [Fact]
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

        Assert.False(result.Succeeded);
        await db.Entry(medicine).ReloadAsync();
        Assert.Equal("Existing medicine", medicine.Name);
        Assert.Equal(DateTime.Today.AddDays(30), medicine.ExpiryDate);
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

    private static ApplicationDbContext CreateDb(SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;
        return new ApplicationDbContext(options);
    }
}

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PupCms.Web.Data;
using PupCms.Web.Services;
using PupCms.Web.ViewModels;

namespace PupCms.Tests;

public class PatientServiceTests
{
    [Fact]
    public async Task CreateAsync_ReturnsIdOfCreatedPatient()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.EnsureCreatedAsync();

        var service = new PatientService(db);
        var result = await service.CreateAsync(new PatientFormViewModel
        {
            IdNumber = "TEST-STUDENT-002",
            FirstName = "Sample",
            LastName = "Patient",
            Sex = "Female",
            DateOfBirth = new DateTime(2005, 1, 1),
            College = "CCIS",
            Program = "BSIT",
            YearLevel = 1,
            ContactNo = "09123456789",
            EmergencyContactName = "Sample Contact",
            EmergencyContactNo = "09987654321"
        });

        Assert.True(result.Succeeded);
        Assert.NotNull(result.PatientId);
        Assert.True(await db.Patients.AnyAsync(patient => patient.PatientId == result.PatientId));
    }
}

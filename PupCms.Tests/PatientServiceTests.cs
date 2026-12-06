using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using PupCms.Web.Data;
using PupCms.Web.Services;
using PupCms.Web.ViewModels;

namespace PupCms.Tests;

public class PatientServiceTests
{
    [Theory]
    [InlineData("2024-12345-MN-0", true)]
    [InlineData("2024-1234-MN-0", false)]
    [InlineData("2024-12345-XX-0", false)]
    [InlineData("2024-12345-MN-1", false)]
    [InlineData("0000-12345-MN-0", false)]
    public void StudentIdNumberRules_ValidatesFormatAndYear(string idNumber, bool expected)
    {
        Assert.Equal(expected, PupCms.Web.Models.StudentIdNumberRules.IsValid(idNumber));
    }

    [Fact]
    public void StudentIdNumberRules_RejectsNextCalendarYear()
    {
        var idNumber = $"{DateTime.Today.Year + 1}-12345-MN-0";

        Assert.False(PupCms.Web.Models.StudentIdNumberRules.IsValid(idNumber));
    }

    [Fact]
    public void PatientFormViewModel_RejectsMalformedStudentId()
    {
        var model = new PatientFormViewModel { IdNumber = "2024-12345-XX-0" };
        var results = new List<ValidationResult>();

        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);

        Assert.Contains(results, result => result.MemberNames.Contains(nameof(model.IdNumber)));
    }

    [Fact]
    public void PatientFormViewModel_RejectsFutureDateOfBirth()
    {
        var model = new PatientFormViewModel
        {
            DateOfBirth = DateTime.Today.AddDays(1)
        };
        var results = new List<ValidationResult>();

        var isValid = Validator.TryValidateObject(
            model,
            new ValidationContext(model),
            results,
            validateAllProperties: true);

        Assert.False(isValid);
        Assert.Contains(results, result => result.MemberNames.Contains(nameof(model.DateOfBirth)));
    }

    [Fact]
    public void PatientFormViewModel_AllowsDateOfBirthToday()
    {
        var model = new PatientFormViewModel
        {
            DateOfBirth = DateTime.Today
        };
        var results = new List<ValidationResult>();

        var isValid = Validator.TryValidateObject(
            model,
            new ValidationContext(model),
            results,
            validateAllProperties: true);

        Assert.DoesNotContain(results, result => result.MemberNames.Contains(nameof(model.DateOfBirth)));
    }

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
        var model = new PatientFormViewModel
        {
            IdNumber = "2024-00002-MN-0",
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
        };
        var result = await service.CreateAsync(model);

        Assert.True(result.Succeeded);
        Assert.NotNull(result.PatientId);
        Assert.True(await db.Patients.AnyAsync(patient => patient.PatientId == result.PatientId));

        var duplicateResult = await service.CreateAsync(model);
        Assert.False(duplicateResult.Succeeded);
        Assert.Equal("This ID number is already registered.", duplicateResult.ErrorMessage);
    }
}

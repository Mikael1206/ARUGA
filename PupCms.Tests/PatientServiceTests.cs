using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using PupCms.Web.Data;
using PupCms.Web.Services;
using PupCms.Web.ViewModels;

namespace PupCms.Tests;

public class PatientServiceTests
{
    [TestCase("2024-12345-MN-0", true)]
    [TestCase("2024-1234-MN-0", false)]
    [TestCase("2024-12345-XX-0", false)]
    [TestCase("2024-12345-MN-1", false)]
    [TestCase("0000-12345-MN-0", false)]
    public void StudentIdNumberRules_ValidatesFormatAndYear(string idNumber, bool expected)
    {
        Assert.AreEqual(expected, PupCms.Web.Models.StudentIdNumberRules.IsValid(idNumber));
    }

    [Test]
    public void StudentIdNumberRules_RejectsNextCalendarYear()
    {
        var idNumber = $"{DateTime.Today.Year + 1}-12345-MN-0";

        Assert.IsFalse(PupCms.Web.Models.StudentIdNumberRules.IsValid(idNumber));
    }

    [Test]
    public void PatientFormViewModel_RejectsMalformedStudentId()
    {
        var model = new PatientFormViewModel { IdNumber = "2024-12345-XX-0" };
        var results = new List<ValidationResult>();

        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);

        Assert.IsTrue(results.Any(result => result.MemberNames.Contains(nameof(model.IdNumber))));
    }

    [Test]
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

        Assert.IsFalse(isValid);
        Assert.IsTrue(results.Any(result => result.MemberNames.Contains(nameof(model.DateOfBirth))));
    }

    [Test]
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

        Assert.IsFalse(results.Any(result => result.MemberNames.Contains(nameof(model.DateOfBirth))));
    }

    [Test]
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

        Assert.IsTrue(result.Succeeded);
        Assert.IsNotNull(result.PatientId);
        Assert.IsTrue(await db.Patients.AnyAsync(patient => patient.PatientId == result.PatientId));

        var duplicateResult = await service.CreateAsync(model);
        Assert.IsFalse(duplicateResult.Succeeded);
        Assert.AreEqual("This ID number is already registered.", duplicateResult.ErrorMessage);
    }
}

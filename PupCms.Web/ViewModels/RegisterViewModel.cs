using System.ComponentModel.DataAnnotations;
using PupCms.Web.Models;

namespace PupCms.Web.ViewModels;

public sealed class RegisterViewModel : IValidatableObject
{
    [Required]
    public string Role { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string FullName { get; set; } = string.Empty;

    [StringLength(50)]
    public string? StudentIdNumber { get; set; }

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    [Compare(nameof(Password))]
    public string ConfirmPassword { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Role != AppRoles.Student && Role != AppRoles.Professor)
        {
            yield return new ValidationResult("Choose the Student or Professor role.", new[] { nameof(Role) });
        }

        if (Role == AppRoles.Student && string.IsNullOrWhiteSpace(StudentIdNumber))
        {
            yield return new ValidationResult("Student ID number is required for students.", new[] { nameof(StudentIdNumber) });
        }

        if (Role == AppRoles.Student
            && !string.IsNullOrWhiteSpace(StudentIdNumber)
            && !StudentIdNumberRules.IsValid(StudentIdNumber.Trim()))
        {
            yield return new ValidationResult(
                "Enter a student ID in the format YYYY-12345-MN-0. The year cannot be in the future.",
                new[] { nameof(StudentIdNumber) });
        }
    }
}

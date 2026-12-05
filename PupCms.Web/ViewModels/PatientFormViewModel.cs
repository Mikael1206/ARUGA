using System.ComponentModel.DataAnnotations;
using PupCms.Web.Models;

namespace PupCms.Web.ViewModels;

public sealed class PatientFormViewModel
{
    public int PatientId { get; set; }
    public IReadOnlyList<PatientFollowUpViewModel> FollowUps { get; set; } = [];

    [Required]
    [StringLength(50)]
    [StudentIdNumber]
    [Display(Name = "ID number")]
    public string IdNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    [Display(Name = "First name")]
    public string FirstName { get; set; } = string.Empty;

    [StringLength(100)]
    [Display(Name = "Middle name")]
    public string? MiddleName { get; set; }

    [Required]
    [StringLength(100)]
    [Display(Name = "Last name")]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [StringLength(30)]
    [RegularExpression("^(Female|Male)$", ErrorMessage = "Choose Female or Male.")]
    [Display(Name = "Sex at birth")]
    public string Sex { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Date)]
    [DateOfBirthNotInFuture]
    [Display(Name = "Date of birth")]
    public DateTime? DateOfBirth { get; set; }

    [Required]
    [StringLength(150)]
    [Display(Name = "College")]
    public string College { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    [Display(Name = "Program")]
    public string Program { get; set; } = string.Empty;

    [Range(1, 8)]
    [Display(Name = "Year level")]
    public int YearLevel { get; set; }

    [Required]
    [StringLength(30)]
    [RegularExpression(@"^(09|\+639)\d{9}$", ErrorMessage = "Enter a valid Philippine mobile number (09XXXXXXXXX or +639XXXXXXXXX).")]
    [Display(Name = "Contact number")]
    public string ContactNo { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    [Display(Name = "Emergency contact name")]
    public string EmergencyContactName { get; set; } = string.Empty;

    [Required]
    [StringLength(30)]
    [RegularExpression(@"^(09|\+639)\d{9}$", ErrorMessage = "Enter a valid Philippine mobile number (09XXXXXXXXX or +639XXXXXXXXX).")]
    [Display(Name = "Emergency contact number")]
    public string EmergencyContactNo { get; set; } = string.Empty;
}

public sealed class StudentIdNumberAttribute : ValidationAttribute
{
    public StudentIdNumberAttribute()
    {
        ErrorMessage = "Enter a student ID in the format YYYY-12345-MN-0. The year cannot be in the future.";
    }

    public override bool IsValid(object? value) =>
        value is null || value is string idNumber && StudentIdNumberRules.IsValid(idNumber);
}

public sealed class DateOfBirthNotInFutureAttribute : ValidationAttribute
{
    public DateOfBirthNotInFutureAttribute()
    {
        ErrorMessage = "Date of birth cannot be in the future.";
    }

    public override bool IsValid(object? value) =>
        value is not DateTime dateOfBirth || dateOfBirth.Date <= DateTime.Today;
}

public sealed class PatientFollowUpViewModel
{
    public int FollowUpId { get; set; }
    public int VisitId { get; set; }
    public DateTime ScheduledDate { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}

using System.ComponentModel.DataAnnotations;

namespace PupCms.Web.Models;

public class Patient
{
    public int PatientId { get; set; }

    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }

    [Required]
    [StringLength(50)]
    public string IdNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string LastName { get; set; } = string.Empty;

    [StringLength(100)]
    public string? MiddleName { get; set; }

    [Required]
    [StringLength(30)]
    public string Sex { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    public DateTime DateOfBirth { get; set; }

    [Required]
    [StringLength(150)]
    public string College { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string Program { get; set; } = string.Empty;

    [Range(1, 8)]
    public int YearLevel { get; set; }

    [Required]
    [Phone]
    [StringLength(30)]
    public string ContactNo { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string EmergencyContactName { get; set; } = string.Empty;

    [Required]
    [Phone]
    [StringLength(30)]
    public string EmergencyContactNo { get; set; } = string.Empty;

    public ICollection<Visit> Visits { get; set; } = new List<Visit>();
    public ICollection<FollowUp> FollowUps { get; set; } = new List<FollowUp>();
    public ICollection<MedicalCertificate> MedicalCertificates { get; set; } = new List<MedicalCertificate>();
}

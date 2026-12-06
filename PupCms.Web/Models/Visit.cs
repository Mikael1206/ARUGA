using System.ComponentModel.DataAnnotations;

namespace PupCms.Web.Models;

public class Visit
{
    public int VisitId { get; set; }

    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    [Required]
    public string ClinicianId { get; set; } = string.Empty;
    public ApplicationUser Clinician { get; set; } = null!;

    public DateTime VisitDate { get; set; }

    [Required]
    [StringLength(1000)]
    public string Complaint { get; set; } = string.Empty;

    [Range(typeof(decimal), "0", "100")]
    public decimal Temperature { get; set; }

    [Required]
    [StringLength(30)]
    public string BloodPressure { get; set; } = string.Empty;

    [Range(0, 300)]
    public int PulseRate { get; set; }

    [Required]
    [StringLength(2000)]
    public string Assessment { get; set; } = string.Empty;

    [Required]
    [StringLength(2000)]
    public string ActionTaken { get; set; } = string.Empty;

    public ICollection<FollowUp> FollowUps { get; set; } = new List<FollowUp>();
    public ICollection<MedicineDispensed> MedicinesDispensed { get; set; } = new List<MedicineDispensed>();
    public ICollection<MedicalCertificate> MedicalCertificates { get; set; } = new List<MedicalCertificate>();
}

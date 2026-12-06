using System.ComponentModel.DataAnnotations;

namespace PupCms.Web.Models;

public class MedicalCertificate
{
    public int CertificateId { get; set; }

    [Required]
    [StringLength(100)]
    public string ReferenceNo { get; set; } = string.Empty;

    public int VisitId { get; set; }
    public Visit Visit { get; set; } = null!;

    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    [Required]
    public string IssuedById { get; set; } = string.Empty;
    public ApplicationUser IssuedBy { get; set; } = null!;

    public DateTime IssuedDate { get; set; }
    public DateTime ExcusedFrom { get; set; }
    public DateTime ExcusedTo { get; set; }

    [StringLength(2000)]
    public string? Remarks { get; set; }

    public ICollection<CertificateShare> Shares { get; set; } = new List<CertificateShare>();
}

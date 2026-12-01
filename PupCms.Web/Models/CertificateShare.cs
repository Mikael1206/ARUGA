using System.ComponentModel.DataAnnotations;

namespace PupCms.Web.Models;

public class CertificateShare
{
    public int ShareId { get; set; }

    public int CertificateId { get; set; }
    public MedicalCertificate Certificate { get; set; } = null!;

    [Required]
    public string ProfessorId { get; set; } = string.Empty;
    public ApplicationUser Professor { get; set; } = null!;

    public DateTime SharedAt { get; set; } = DateTime.UtcNow;
    public DateTime? RevokedAt { get; set; }
    public DateTime? ViewedAt { get; set; }
}

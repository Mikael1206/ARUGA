using System.ComponentModel.DataAnnotations;

namespace PupCms.Web.ViewModels;

public sealed class ApprovedProfessorViewModel
{
    public string ProfessorId { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string Identity { get; init; } = string.Empty;
}

public sealed class ShareCertificateViewModel
{
    [Required]
    public int CertificateId { get; set; }

    [Required]
    public string ProfessorId { get; set; } = string.Empty;

    public string? ReferenceNo { get; init; }
    public string? Search { get; init; }
    public bool IsExpired { get; init; }
    public IReadOnlyList<SharedProfessorViewModel> SharedProfessors { get; init; } =
        Array.Empty<SharedProfessorViewModel>();
    public IReadOnlyList<ApprovedProfessorViewModel> Professors { get; init; } =
        Array.Empty<ApprovedProfessorViewModel>();
}

public sealed class SharedProfessorViewModel
{
    public int ShareId { get; init; }
    public string FullName { get; init; } = string.Empty;
    public DateTime SharedAt { get; init; }
}

public sealed class RevokeCertificateShareViewModel
{
    [Required]
    public int ShareId { get; set; }
}

public sealed class ProfessorCertificatesViewModel
{
    public string? Search { get; init; }
    public IReadOnlyList<ProfessorCertificateListItemViewModel> Certificates { get; init; } =
        Array.Empty<ProfessorCertificateListItemViewModel>();
}

public sealed class ProfessorCertificateListItemViewModel
{
    public int CertificateId { get; init; }
    public string ReferenceNo { get; init; } = string.Empty;
    public string StudentName { get; init; } = string.Empty;
    public DateTime ExcusedFrom { get; init; }
    public DateTime ExcusedTo { get; init; }
    public string? Remarks { get; init; }
}

public sealed class ProfessorCertificateDetailViewModel
{
    public int CertificateId { get; init; }
    public string ReferenceNo { get; init; } = string.Empty;
    public string StudentName { get; init; } = string.Empty;
    public int YearLevel { get; init; }
    public string IdNumber { get; init; } = string.Empty;
    public string College { get; init; } = string.Empty;
    public string Program { get; init; } = string.Empty;
    public DateTime IssuedDate { get; init; }
    public DateTime ExcusedFrom { get; init; }
    public DateTime ExcusedTo { get; init; }
    public string? Remarks { get; init; }
    public string IssuingClinician { get; init; } = string.Empty;
    public string VerificationMark { get; init; } = "Issued by PUP Clinic";
}

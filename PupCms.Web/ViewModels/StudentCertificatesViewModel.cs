namespace PupCms.Web.ViewModels;

public sealed class StudentCertificatesViewModel
{
    public IReadOnlyList<StudentCertificateListItemViewModel> Certificates { get; init; } =
        Array.Empty<StudentCertificateListItemViewModel>();
}

public sealed class StudentCertificateListItemViewModel
{
    public int CertificateId { get; init; }
    public int? ActiveShareId { get; init; }
    public string ReferenceNo { get; init; } = string.Empty;
    public DateTime IssuedDate { get; init; }
    public DateTime ExcusedFrom { get; init; }
    public DateTime ExcusedTo { get; init; }
    public string ShareStatus { get; set; } = "Not shared";
    public bool HasActiveShare { get; init; }
}

public sealed class StudentCertificateDetailsViewModel
{
    public int CertificateId { get; init; }
    public string ReferenceNo { get; init; } = string.Empty;
    public string StudentName { get; init; } = string.Empty;
    public int YearLevel { get; init; }
    public string IdNumber { get; init; } = string.Empty;
    public string College { get; init; } = string.Empty;
    public string Program { get; init; } = string.Empty;
    public string Remarks { get; init; } = "None";
    public string IssuingClinician { get; init; } = "None";
    public DateTime IssuedDate { get; init; }
    public DateTime ExcusedFrom { get; init; }
    public DateTime ExcusedTo { get; init; }
}

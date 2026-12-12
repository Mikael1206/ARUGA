namespace PupCms.Web.ViewModels;

public sealed class StudentCertificatesViewModel
{
    public IReadOnlyList<StudentCertificateListItemViewModel> Certificates { get; init; } =
        Array.Empty<StudentCertificateListItemViewModel>();
    public IReadOnlyList<ApprovedProfessorViewModel> Professors { get; init; } =
        Array.Empty<ApprovedProfessorViewModel>();
}

public sealed class StudentCertificateListItemViewModel
{
    public int CertificateId { get; init; }
    public int? ActiveShareId { get; init; }
    public string ReferenceNo { get; init; } = string.Empty;
    public DateTime IssuedDate { get; init; }
    public DateTime ExcusedFrom { get; init; }
    public DateTime ExcusedTo { get; init; }
    public string ShareStatus { get; init; } = "Not shared";
}

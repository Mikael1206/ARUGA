namespace PupCms.Web.ViewModels;

public sealed class StudentCertificatesViewModel
{
    public IReadOnlyList<StudentCertificateListItemViewModel> Certificates { get; init; } =
        Array.Empty<StudentCertificateListItemViewModel>();
}

public sealed class StudentCertificateListItemViewModel
{
    public string ReferenceNo { get; init; } = string.Empty;
    public DateTime IssuedDate { get; init; }
    public DateTime ExcusedFrom { get; init; }
    public DateTime ExcusedTo { get; init; }
    public bool HasActiveShare { get; init; }
}

namespace PupCms.Web.ViewModels;

public sealed class AdminCertificateListViewModel
{
    public string? SearchTerm { get; init; }
    public IReadOnlyList<AdminCertificateListItemViewModel> Certificates { get; init; } = [];
}

public sealed class AdminCertificateListItemViewModel
{
    public int CertificateId { get; init; }
    public string ReferenceNo { get; init; } = string.Empty;
    public string StudentName { get; init; } = string.Empty;
    public DateTime VisitDate { get; init; }
    public DateTime IssuedDate { get; init; }
    public DateTime ExcusedFrom { get; init; }
    public DateTime ExcusedTo { get; init; }
    public string IssuedByName { get; init; } = string.Empty;
    public string ShareStatus { get; init; } = "Not shared";
    public bool IsShared { get; init; }
}

using PupCms.Web.ViewModels;

namespace PupCms.Web.Services;

public interface ICertificateService
{
    Task<IssueCertificateViewModel?> GetIssueFormAsync(int visitId);
    Task<int?> CreateAsync(IssueCertificateViewModel model, string issuedById, DateTime issuedDate);
    Task<CertificatePrintViewModel?> GetForPrintAsync(int certificateId);
    Task<IReadOnlyList<AdminCertificateListItemViewModel>> GetAdminCertificatesAsync(string? searchTerm);
    Task<IReadOnlyList<StudentCertificateListItemViewModel>> GetStudentCertificatesAsync(string userId);
    Task<StudentCertificateListItemViewModel?> GetStudentCertificateAsync(int certificateId, string userId);
    Task<StudentCertificateDetailsViewModel?> GetStudentCertificateDetailsAsync(int certificateId, string userId);
}

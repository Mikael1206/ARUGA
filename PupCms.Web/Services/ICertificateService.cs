using PupCms.Web.ViewModels;

namespace PupCms.Web.Services;

public interface ICertificateService
{
    Task<IssueCertificateViewModel?> GetIssueFormAsync(int visitId);
    Task<int?> CreateAsync(IssueCertificateViewModel model, string issuedById, DateTime issuedDate);
    Task<CertificatePrintViewModel?> GetForPrintAsync(int certificateId);
}

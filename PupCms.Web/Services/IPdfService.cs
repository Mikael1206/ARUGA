using PupCms.Web.ViewModels;

namespace PupCms.Web.Services;

public interface IPdfService
{
    byte[] GenerateCertificatePdf(CertificatePrintViewModel certificate);
    string CreateCertificateFileName(CertificatePrintViewModel certificate);
}

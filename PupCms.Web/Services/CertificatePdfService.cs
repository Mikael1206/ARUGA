using PupCms.Web.ViewModels;

namespace PupCms.Web.Services;

public sealed class CertificatePdfService : IPdfService
{
    public byte[] GenerateCertificatePdf(CertificatePrintViewModel certificate) =>
        CertificatePdfGenerator.Generate(certificate);

    public string CreateCertificateFileName(CertificatePrintViewModel certificate) =>
        CertificatePdfGenerator.CreateFileName(certificate);
}

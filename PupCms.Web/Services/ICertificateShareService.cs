using PupCms.Web.ViewModels;

namespace PupCms.Web.Services;

public interface ICertificateShareService
{
    Task<IReadOnlyList<StudentCertificateListItemViewModel>> GetStudentCertificatesAsync(string studentUserId);
    Task<IReadOnlyList<ApprovedProfessorViewModel>> GetApprovedProfessorsAsync();
    Task<ShareCertificateViewModel?> GetShareOptionsAsync(
        int certificateId,
        string studentUserId,
        string? search);
    Task<CertificateShareResult> ShareAsync(int certificateId, string professorId, string studentUserId);
    Task<CertificateShareResult> RevokeAsync(int shareId, string studentUserId);
    Task<IReadOnlyList<ProfessorCertificateListItemViewModel>> GetProfessorCertificatesAsync(
        string professorUserId,
        string? search);
    Task<ProfessorCertificateDetailViewModel?> GetProfessorCertificateAsync(
        int certificateId,
        string professorUserId);
}

public sealed record CertificateShareResult(
    bool Succeeded,
    string? ErrorMessage,
    int? CertificateId = null);

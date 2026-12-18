using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PupCms.Web.Data;
using PupCms.Web.Models;
using PupCms.Web.ViewModels;

namespace PupCms.Web.Services;

public sealed class CertificateShareService : ICertificateShareService
{
    private static DateTime GetToday() => DateTime.Today;

    private readonly ApplicationDbContext _db;
    private readonly IAuditService _auditService;

    public CertificateShareService(ApplicationDbContext db, IAuditService auditService)
    {
        _db = db;
        _auditService = auditService;
    }

    public async Task<IReadOnlyList<StudentCertificateListItemViewModel>> GetStudentCertificatesAsync(
        string studentUserId)
    {
        if (string.IsNullOrWhiteSpace(studentUserId))
        {
            return Array.Empty<StudentCertificateListItemViewModel>();
        }

        var certificates = await _db.MedicalCertificates
            .AsNoTracking()
            .Where(certificate => certificate.Patient.UserId == studentUserId)
            .OrderByDescending(certificate => certificate.IssuedDate)
            .Select(certificate => new StudentCertificateListItemViewModel
            {
                CertificateId = certificate.CertificateId,
                ReferenceNo = certificate.ReferenceNo,
                IssuedDate = certificate.IssuedDate,
                ExcusedFrom = certificate.ExcusedFrom,
                ExcusedTo = certificate.ExcusedTo,
                ShareStatus = "Not shared"
            })
            .ToListAsync();

        foreach (var certificate in certificates)
        {
            var professorNames = await _db.CertificateShares
                .AsNoTracking()
                .Where(share => share.CertificateId == certificate.CertificateId && share.RevokedAt == null)
                .Select(share => share.Professor.FullName)
                .ToListAsync();
            certificate.ShareStatus = professorNames.Count == 0
                ? "Not shared"
                : "Shared with " + string.Join(", ", professorNames);
        }

        return certificates;
    }

    public async Task<IReadOnlyList<ApprovedProfessorViewModel>> GetApprovedProfessorsAsync()
    {
        var professorRoleId = await _db.Roles
            .AsNoTracking()
            .Where(role => role.Name == AppRoles.Professor)
            .Select(role => role.Id)
            .SingleOrDefaultAsync();

        if (string.IsNullOrWhiteSpace(professorRoleId))
        {
            return Array.Empty<ApprovedProfessorViewModel>();
        }

        return await _db.Users
            .AsNoTracking()
            .Where(user => user.IsApproved
                && _db.Set<IdentityUserRole<string>>().Any(
                    userRole => userRole.UserId == user.Id && userRole.RoleId == professorRoleId))
            .OrderBy(user => user.FullName)
            .Select(user => new ApprovedProfessorViewModel
            {
                ProfessorId = user.Id,
                FullName = user.FullName
            })
            .ToListAsync();
    }

    public async Task<ShareCertificateViewModel?> GetShareOptionsAsync(
        int certificateId,
        string studentUserId,
        string? search)
    {
        if (string.IsNullOrWhiteSpace(studentUserId))
        {
            return null;
        }

        var certificate = await _db.MedicalCertificates
            .AsNoTracking()
            .Where(candidate => candidate.CertificateId == certificateId
                && candidate.Patient.UserId == studentUserId)
            .Select(candidate => new
            {
                candidate.CertificateId,
                candidate.ReferenceNo,
                candidate.ExcusedTo
            })
            .SingleOrDefaultAsync();
        if (certificate is null)
        {
            return null;
        }

        var activeShares = await _db.CertificateShares
            .AsNoTracking()
            .Where(share => share.CertificateId == certificateId && share.RevokedAt == null)
            .OrderBy(share => share.Professor.FullName)
            .Select(share => new SharedProfessorViewModel
            {
                ShareId = share.ShareId,
                FullName = share.Professor.FullName,
                SharedAt = share.SharedAt
            })
            .ToListAsync();

        var activeProfessorIds = await _db.CertificateShares
            .AsNoTracking()
            .Where(share => share.CertificateId == certificateId && share.RevokedAt == null)
            .Select(share => share.ProfessorId)
            .ToListAsync();

        var professorRoleId = await _db.Roles
            .AsNoTracking()
            .Where(role => role.Name == AppRoles.Professor)
            .Select(role => role.Id)
            .SingleOrDefaultAsync();
        var normalizedSearch = search?.Trim();
        var professorQuery = _db.Users
            .AsNoTracking()
            .Where(user => user.IsApproved
                && professorRoleId != null
                && _db.Set<IdentityUserRole<string>>().Any(
                    userRole => userRole.UserId == user.Id && userRole.RoleId == professorRoleId));

        if (!string.IsNullOrWhiteSpace(normalizedSearch))
        {
            professorQuery = professorQuery.Where(user =>
                user.FullName.Contains(normalizedSearch));
        }

        return new ShareCertificateViewModel
        {
            CertificateId = certificate.CertificateId,
            ReferenceNo = certificate.ReferenceNo,
            Search = search,
            IsExpired = certificate.ExcusedTo.Date < GetToday(),
            SharedProfessors = activeShares,
            Professors = await professorQuery
                .Where(user => !activeProfessorIds.Contains(user.Id))
                .OrderBy(user => user.FullName)
                .Select(user => new ApprovedProfessorViewModel
                {
                    ProfessorId = user.Id,
                    FullName = user.FullName,
                    Identity = user.Email ?? user.UserName ?? string.Empty
                })
                .ToListAsync()
        };
    }

    public async Task<CertificateShareResult> ShareAsync(
        int certificateId,
        string professorId,
        string studentUserId)
    {
        var certificate = await _db.MedicalCertificates
            .SingleOrDefaultAsync(candidate => candidate.CertificateId == certificateId);

        if (certificate is null || certificate.PatientId == 0)
        {
            return new(false, "The certificate could not be found.");
        }

        var ownsCertificate = await _db.Patients
            .AsNoTracking()
            .AnyAsync(patient => patient.PatientId == certificate.PatientId
                && patient.UserId == studentUserId);
        if (!ownsCertificate)
        {
            return new(false, "You can only share certificates issued to your own patient record.");
        }

        if (certificate.ExcusedTo.Date < GetToday())
        {
            return new(false, "This certificate is past its excused date and can no longer be shared.");
        }

        var professorRoleId = await _db.Roles
            .AsNoTracking()
            .Where(role => role.Name == AppRoles.Professor)
            .Select(role => role.Id)
            .SingleOrDefaultAsync();

        var professor = await _db.Users
            .AsNoTracking()
            .Where(user => user.Id == professorId
                && user.IsApproved
                && professorRoleId != null
                && _db.Set<IdentityUserRole<string>>().Any(
                    userRole => userRole.UserId == user.Id && userRole.RoleId == professorRoleId))
            .SingleOrDefaultAsync();

        if (professor is null)
        {
            return new(false, "Choose an approved professor.");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();
        var duplicate = await _db.CertificateShares.AnyAsync(share =>
            share.CertificateId == certificateId
            && share.ProfessorId == professorId
            && share.RevokedAt == null);
        if (duplicate)
        {
            await transaction.RollbackAsync();
            return new(false, "This certificate is already actively shared with that professor.");
        }

        _db.CertificateShares.Add(new CertificateShare
        {
            CertificateId = certificateId,
            ProfessorId = professorId,
            SharedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
        await _auditService.LogAsync(studentUserId, "Shared", "MedicalCertificate", certificateId.ToString());
        await transaction.CommitAsync();
        return new(true, null);
    }

    public async Task<CertificateShareResult> RevokeAsync(int shareId, string studentUserId)
    {
        var share = await _db.CertificateShares
            .Include(candidate => candidate.Certificate)
            .ThenInclude(certificate => certificate.Patient)
            .SingleOrDefaultAsync(candidate => candidate.ShareId == shareId);

        if (share is null
            || share.RevokedAt != null
            || share.Certificate.Patient.UserId != studentUserId)
        {
            return new(false, "The active share could not be found for your certificate.");
        }

        share.RevokedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        await _auditService.LogAsync(studentUserId, "Revoked", "MedicalCertificate", share.CertificateId.ToString());
        return new(true, null, share.CertificateId);
    }

    public async Task<IReadOnlyList<ProfessorCertificateListItemViewModel>> GetProfessorCertificatesAsync(
        string professorUserId,
        string? search)
    {
        var certificates = await _db.MedicalCertificates
            .AsNoTracking()
            .Where(certificate => certificate.Shares.Any(
                share => share.ProfessorId == professorUserId && share.RevokedAt == null))
            .OrderByDescending(certificate => certificate.IssuedDate)
            .Select(certificate => new ProfessorCertificateListItemViewModel
            {
                CertificateId = certificate.CertificateId,
                ReferenceNo = certificate.ReferenceNo,
                StudentName = certificate.Patient.MiddleName == null || certificate.Patient.MiddleName == ""
                    ? certificate.Patient.FirstName + " " + certificate.Patient.LastName
                    : certificate.Patient.FirstName + " " + certificate.Patient.MiddleName + " "
                        + certificate.Patient.LastName,
                ExcusedFrom = certificate.ExcusedFrom,
                ExcusedTo = certificate.ExcusedTo,
                Remarks = certificate.Remarks
            })
            .ToListAsync();

        var normalizedSearch = search?.Trim();
        if (!string.IsNullOrWhiteSpace(normalizedSearch))
        {
            certificates = certificates
                .Where(certificate => certificate.StudentName.Contains(
                    normalizedSearch,
                    StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return certificates;
    }

    public async Task<ProfessorCertificateDetailViewModel?> GetProfessorCertificateAsync(
        int certificateId,
        string professorUserId)
    {
        var share = await _db.CertificateShares
            .Include(candidate => candidate.Certificate)
            .ThenInclude(certificate => certificate.Patient)
            .Include(candidate => candidate.Certificate)
            .ThenInclude(certificate => certificate.IssuedBy)
            .SingleOrDefaultAsync(candidate =>
                candidate.CertificateId == certificateId
                && candidate.ProfessorId == professorUserId
                && candidate.RevokedAt == null);

        if (share is null)
        {
            return null;
        }

        var certificate = share.Certificate;
        var patient = certificate.Patient;
        if (share.ViewedAt == null)
        {
            share.ViewedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }

        await _auditService.LogAsync(
            professorUserId,
            "Viewed",
            "MedicalCertificate",
            certificate.CertificateId.ToString());

        return new ProfessorCertificateDetailViewModel
        {
            CertificateId = certificate.CertificateId,
            ReferenceNo = certificate.ReferenceNo,
            StudentName = patient.MiddleName == null || patient.MiddleName == ""
                ? patient.FirstName + " " + patient.LastName
                : patient.FirstName + " " + patient.MiddleName + " " + patient.LastName,
            YearLevel = patient.YearLevel,
            IdNumber = string.IsNullOrWhiteSpace(patient.IdNumber) ? "None" : patient.IdNumber.Trim(),
            College = string.IsNullOrWhiteSpace(patient.College) ? "None" : patient.College.Trim(),
            Program = string.IsNullOrWhiteSpace(patient.Program) ? "None" : patient.Program.Trim(),
            IssuedDate = certificate.IssuedDate,
            ExcusedFrom = certificate.ExcusedFrom,
            ExcusedTo = certificate.ExcusedTo,
            Remarks = string.IsNullOrWhiteSpace(certificate.Remarks) ? "None" : certificate.Remarks.Trim(),
            IssuingClinician = string.IsNullOrWhiteSpace(certificate.IssuedBy.FullName)
                ? "None"
                : certificate.IssuedBy.FullName.Trim(),
            VerificationMark = "Issued by PUP Clinic"
        };
    }
}

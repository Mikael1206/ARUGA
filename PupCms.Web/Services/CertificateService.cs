using Microsoft.EntityFrameworkCore;
using PupCms.Web.Data;
using PupCms.Web.Models;
using PupCms.Web.ViewModels;

namespace PupCms.Web.Services;

public sealed class CertificateService : ICertificateService
{
    private readonly ApplicationDbContext _db;

    public CertificateService(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<IssueCertificateViewModel?> GetIssueFormAsync(int visitId)
    {
        return _db.Visits
            .AsNoTracking()
            .Where(visit => visit.VisitId == visitId)
            .Select(visit => new IssueCertificateViewModel
            {
                VisitId = visit.VisitId,
                PatientName = visit.Patient.MiddleName == null || visit.Patient.MiddleName == ""
                    ? visit.Patient.FirstName + " " + visit.Patient.LastName
                    : visit.Patient.FirstName + " " + visit.Patient.MiddleName + " " + visit.Patient.LastName,
                IdNumber = visit.Patient.IdNumber,
                College = visit.Patient.College,
                Program = visit.Patient.Program
            })
            .SingleOrDefaultAsync();
    }

    public async Task<int?> CreateAsync(
        IssueCertificateViewModel model,
        string issuedById,
        DateTime issuedDate)
    {
        if (model.ExcusedFrom is not DateTime excusedFrom
            || model.ExcusedTo is not DateTime excusedTo)
        {
            throw new ArgumentException("Both excused dates are required.", nameof(model));
        }

        if (excusedTo.Date < excusedFrom.Date)
        {
            throw new ArgumentException(
                "The excused-to date cannot be before the excused-from date.",
                nameof(model));
        }

        var visitDetails = await _db.Visits
            .AsNoTracking()
            .Where(visit => visit.VisitId == model.VisitId)
            .Select(visit => new { visit.VisitId, visit.PatientId })
            .SingleOrDefaultAsync();
        if (visitDetails is null)
        {
            return null;
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();

        string temporaryReference;
        do
        {
            temporaryReference = $"PENDING-{Guid.NewGuid():N}";
        }
        while (await _db.MedicalCertificates.AnyAsync(
                   certificate => certificate.ReferenceNo == temporaryReference));

        var certificate = new MedicalCertificate
        {
            ReferenceNo = temporaryReference,
            VisitId = visitDetails.VisitId,
            PatientId = visitDetails.PatientId,
            IssuedById = issuedById,
            IssuedDate = issuedDate.Date,
            ExcusedFrom = excusedFrom.Date,
            ExcusedTo = excusedTo.Date,
            Remarks = string.IsNullOrWhiteSpace(model.Remarks) ? null : model.Remarks.Trim()
        };

        _db.MedicalCertificates.Add(certificate);
        await _db.SaveChangesAsync();

        var referenceNo = $"PUP-MC-{certificate.CertificateId:D8}";
        if (await _db.MedicalCertificates.AnyAsync(
                candidate => candidate.ReferenceNo == referenceNo))
        {
            throw new InvalidOperationException(
                $"The generated certificate reference number '{referenceNo}' is already in use.");
        }

        certificate.ReferenceNo = referenceNo;
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return certificate.CertificateId;
    }

    public Task<CertificatePrintViewModel?> GetForPrintAsync(int certificateId)
    {
        return _db.MedicalCertificates
            .AsNoTracking()
            .Where(certificate => certificate.CertificateId == certificateId)
            .Select(certificate => new CertificatePrintViewModel
            {
                ReferenceNo = certificate.ReferenceNo,
                PatientName = certificate.Patient.MiddleName == null
                    || certificate.Patient.MiddleName == ""
                    ? certificate.Patient.FirstName + " " + certificate.Patient.LastName
                    : certificate.Patient.FirstName + " " + certificate.Patient.MiddleName + " "
                        + certificate.Patient.LastName,
                IdNumber = certificate.Patient.IdNumber,
                College = certificate.Patient.College,
                Program = certificate.Patient.Program,
                IssuedDate = certificate.IssuedDate,
                ExcusedFrom = certificate.ExcusedFrom,
                ExcusedTo = certificate.ExcusedTo,
                Remarks = certificate.Remarks,
                IssuingClinician = certificate.IssuedBy.FullName
            })
            .SingleOrDefaultAsync();
    }

    public async Task<IReadOnlyList<StudentCertificateListItemViewModel>> GetStudentCertificatesAsync(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Array.Empty<StudentCertificateListItemViewModel>();
        }

        return await _db.MedicalCertificates
            .AsNoTracking()
            .Where(certificate => certificate.Patient.UserId == userId)
            .OrderByDescending(certificate => certificate.IssuedDate)
            .Select(certificate => new StudentCertificateListItemViewModel
            {
                CertificateId = certificate.CertificateId,
                ReferenceNo = certificate.ReferenceNo,
                IssuedDate = certificate.IssuedDate,
                ExcusedFrom = certificate.ExcusedFrom,
                ExcusedTo = certificate.ExcusedTo,
                HasActiveShare = certificate.Shares.Any(share => share.RevokedAt == null)
            })
            .ToListAsync();
    }

    public async Task<StudentCertificateListItemViewModel?> GetStudentCertificateAsync(int certificateId, string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return null;
        }

        return await _db.MedicalCertificates
            .AsNoTracking()
            .Where(certificate => certificate.CertificateId == certificateId
                && certificate.Patient.UserId == userId)
            .Select(certificate => new StudentCertificateListItemViewModel
            {
                CertificateId = certificate.CertificateId,
                ReferenceNo = certificate.ReferenceNo,
                IssuedDate = certificate.IssuedDate,
                ExcusedFrom = certificate.ExcusedFrom,
                ExcusedTo = certificate.ExcusedTo,
                HasActiveShare = certificate.Shares.Any(share => share.RevokedAt == null)
            })
            .SingleOrDefaultAsync();
    }

    public async Task<StudentCertificateDetailsViewModel?> GetStudentCertificateDetailsAsync(
        int certificateId,
        string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return null;
        }

        var model = await _db.MedicalCertificates
            .AsNoTracking()
            .Where(certificate => certificate.CertificateId == certificateId
                && certificate.Patient.UserId == userId)
            .Select(certificate => new
            {
                certificate.CertificateId,
                certificate.ReferenceNo,
                FirstName = certificate.Patient.FirstName,
                MiddleName = certificate.Patient.MiddleName,
                LastName = certificate.Patient.LastName,
                certificate.Patient.YearLevel,
                certificate.Remarks,
                IssuingClinician = certificate.IssuedBy.FullName,
                certificate.IssuedDate,
                certificate.ExcusedFrom,
                certificate.ExcusedTo
            })
            .SingleOrDefaultAsync();

        if (model is null)
        {
            return null;
        }

        var patientName = string.IsNullOrWhiteSpace(model.MiddleName)
            ? $"{model.FirstName} {model.LastName}"
            : $"{model.FirstName} {model.MiddleName} {model.LastName}";

        return new StudentCertificateDetailsViewModel
        {
            CertificateId = model.CertificateId,
            ReferenceNo = model.ReferenceNo,
            StudentName = patientName,
            YearLevel = model.YearLevel,
            Remarks = string.IsNullOrWhiteSpace(model.Remarks) ? "None" : model.Remarks.Trim(),
            IssuingClinician = string.IsNullOrWhiteSpace(model.IssuingClinician)
                ? "None"
                : model.IssuingClinician,
            IssuedDate = model.IssuedDate,
            ExcusedFrom = model.ExcusedFrom,
            ExcusedTo = model.ExcusedTo
        };
    }
}

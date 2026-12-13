using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PupCms.Web.Controllers;
using PupCms.Web.Services;
using PupCms.Web.ViewModels;

namespace PupCms.Tests;

public sealed class CertificatesControllerTests
{
    [Theory]
    [InlineData(nameof(CertificatesController.Details))]
    [InlineData(nameof(CertificatesController.Print))]
    [InlineData(nameof(CertificatesController.DownloadPdf))]
    public void DetailsPrintAndDownloadActionsRequireTheAdminRole(string actionName)
    {
        var action = typeof(CertificatesController).GetMethod(actionName);

        Assert.NotNull(action);
        Assert.Equal("Admin", action.GetCustomAttribute<AuthorizeAttribute>()?.Roles);
    }

    [Fact]
    public async Task MissingCertificateReturnsNotFoundForDetailsPrintAndPdf()
    {
        var controller = CreateController(new StubCertificateService(null));

        Assert.IsType<NotFoundResult>(await controller.Details(999));
        Assert.IsType<NotFoundResult>(await controller.Print(999));
        Assert.IsType<NotFoundResult>(await controller.DownloadPdf(999));
    }

    [Fact]
    public async Task DetailsAndPrintUseTheSameCertificateView()
    {
        var model = CreateCertificate();
        var controller = CreateController(new StubCertificateService(model));

        var details = Assert.IsType<ViewResult>(await controller.Details(1));
        var print = Assert.IsType<ViewResult>(await controller.Print(1));

        Assert.Equal("Print", details.ViewName);
        Assert.Equal("Print", print.ViewName);
        Assert.Same(model, details.Model);
        Assert.Same(model, print.Model);
    }

    [Fact]
    public async Task DownloadPdfReturnsPdfFileWithReferenceBasedName()
    {
        var controller = CreateController(new StubCertificateService(CreateCertificate()));

        var result = Assert.IsType<FileContentResult>(await controller.DownloadPdf(1));
        var pdfText = System.Text.Encoding.ASCII.GetString(result.FileContents);

        Assert.Equal("application/pdf", result.ContentType);
        Assert.Equal("Medical-Certificate-PUP-MC-00000001.pdf", result.FileDownloadName);
        Assert.StartsWith("%PDF-1.4", pdfText, StringComparison.Ordinal);
        Assert.Contains("/Count 1", pdfText, StringComparison.Ordinal);
        Assert.Contains("Student One Test", pdfText, StringComparison.Ordinal);
        Assert.DoesNotContain("Assessment", pdfText, StringComparison.Ordinal);
    }

    private static CertificatesController CreateController(ICertificateService certificateService) =>
        new(certificateService, new StubAuditService(), new CertificatePdfService(), TimeProvider.System)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };

    private static CertificatePrintViewModel CreateCertificate() =>
        new()
        {
            PatientId = 22,
            ReferenceNo = "PUP-MC-00000001",
            PatientName = "Student One Test",
            YearLevel = 2,
            IdNumber = "2024-00001-MN-0",
            College = "CCIS",
            Program = "BSCS",
            IssuedDate = new DateTime(2026, 12, 12),
            ExcusedFrom = new DateTime(2026, 12, 12),
            ExcusedTo = new DateTime(2026, 12, 13),
            Remarks = "None",
            IssuingClinician = "Clinic User"
        };

    private sealed class StubCertificateService(CertificatePrintViewModel? certificate) : ICertificateService
    {
        public Task<IssueCertificateViewModel?> GetIssueFormAsync(int visitId) =>
            Task.FromResult<IssueCertificateViewModel?>(null);

        public Task<int?> CreateAsync(IssueCertificateViewModel model, string issuedById, DateTime issuedDate) =>
            Task.FromResult<int?>(null);

        public Task<CertificatePrintViewModel?> GetForPrintAsync(int certificateId) =>
            Task.FromResult(certificate);

        public Task<IReadOnlyList<StudentCertificateListItemViewModel>> GetStudentCertificatesAsync(string userId) =>
            Task.FromResult<IReadOnlyList<StudentCertificateListItemViewModel>>([]);

        public Task<StudentCertificateListItemViewModel?> GetStudentCertificateAsync(int certificateId, string userId) =>
            Task.FromResult<StudentCertificateListItemViewModel?>(null);

        public Task<StudentCertificateDetailsViewModel?> GetStudentCertificateDetailsAsync(int certificateId, string userId) =>
            Task.FromResult<StudentCertificateDetailsViewModel?>(null);
    }

    private sealed class StubAuditService : IAuditService
    {
        public Task LogAsync(string userId, string action, string entityName, string entityId) =>
            Task.CompletedTask;

        public Task<IReadOnlyList<AuditLogItemViewModel>> GetAsync(
            string? userId,
            DateTime? from,
            DateTime? to) =>
            Task.FromResult<IReadOnlyList<AuditLogItemViewModel>>([]);

        public Task<IReadOnlyList<AuditUserFilterViewModel>> GetUsersAsync() =>
            Task.FromResult<IReadOnlyList<AuditUserFilterViewModel>>([]);
    }
}

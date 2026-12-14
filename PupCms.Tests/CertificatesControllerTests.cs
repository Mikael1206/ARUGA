using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using PupCms.Web.Controllers;
using PupCms.Web.Services;
using PupCms.Web.ViewModels;

namespace PupCms.Tests;

public sealed class CertificatesControllerTests
{
    [Theory]
    [InlineData(nameof(CertificatesController.Index))]
    [InlineData(nameof(CertificatesController.Details))]
    [InlineData(nameof(CertificatesController.Print))]
    [InlineData(nameof(CertificatesController.DownloadPdf))]
    public void CertificateActionsRequireTheAdminRole(string actionName)
    {
        var action = typeof(CertificatesController).GetMethod(actionName);

        Assert.NotNull(action);
        var roles = action.GetCustomAttribute<AuthorizeAttribute>()?.Roles;
        Assert.Equal("Admin", roles);
        Assert.DoesNotContain("Student", roles!.Split(','));
        Assert.DoesNotContain("Professor", roles.Split(','));
    }

    [Fact]
    public async Task IndexReturnsTheCertificateListViewModel()
    {
        var item = new AdminCertificateListItemViewModel
        {
            CertificateId = 1,
            ReferenceNo = "PUP-MC-00000001",
            StudentName = "Student One Test",
            IssuedDate = new DateTime(2026, 12, 12),
            ExcusedFrom = new DateTime(2026, 12, 12),
            ExcusedTo = new DateTime(2026, 12, 13)
        };
        var controller = CreateController(new StubCertificateService(null, [item]));

        var result = Assert.IsType<ViewResult>(await controller.Index("Student"));
        var model = Assert.IsType<AdminCertificateListViewModel>(result.Model);

        Assert.Equal("Student", model.SearchTerm);
        Assert.Same(item, Assert.Single(model.Certificates));
        var itemProperties = typeof(AdminCertificateListItemViewModel)
            .GetProperties()
            .Select(property => property.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain(itemProperties, name => name.Contains("Assessment", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(itemProperties, name => name.Contains("Diagnosis", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(itemProperties, name => name.Contains("VisitId", StringComparison.OrdinalIgnoreCase));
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
    public async Task PrintFallsBackToCertificateListForNonLocalReturnUrl()
    {
        var controller = CreateController(new StubCertificateService(CreateCertificate()));
        var urlHelper = new StubUrlHelper();
        controller.Url = urlHelper;

        var result = Assert.IsType<ViewResult>(
            await controller.Print(1, "Student", "https://example.com/"));

        Assert.Equal("/Certificates?searchTerm=Student", result.ViewData["BackUrl"]);
        Assert.False(urlHelper.LastIsLocal);
        Assert.Equal("Index", urlHelper.LastActionContext?.Action);
        Assert.Equal(
            "Student",
            urlHelper.LastActionContext?.Values?.GetType().GetProperty("searchTerm")?.GetValue(
                urlHelper.LastActionContext.Values)?.ToString());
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
            Url = new StubUrlHelper(),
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

    private sealed class StubCertificateService(
        CertificatePrintViewModel? certificate,
        IReadOnlyList<AdminCertificateListItemViewModel>? adminCertificates = null) : ICertificateService
    {
        public Task<IssueCertificateViewModel?> GetIssueFormAsync(int visitId) =>
            Task.FromResult<IssueCertificateViewModel?>(null);

        public Task<int?> CreateAsync(IssueCertificateViewModel model, string issuedById, DateTime issuedDate) =>
            Task.FromResult<int?>(null);

        public Task<CertificatePrintViewModel?> GetForPrintAsync(int certificateId) =>
            Task.FromResult(certificate);

        public Task<IReadOnlyList<AdminCertificateListItemViewModel>> GetAdminCertificatesAsync(string? searchTerm) =>
            Task.FromResult(adminCertificates ?? (IReadOnlyList<AdminCertificateListItemViewModel>)[]);

        public Task<IReadOnlyList<StudentCertificateListItemViewModel>> GetStudentCertificatesAsync(string userId) =>
            Task.FromResult<IReadOnlyList<StudentCertificateListItemViewModel>>([]);

        public Task<StudentCertificateListItemViewModel?> GetStudentCertificateAsync(int certificateId, string userId) =>
            Task.FromResult<StudentCertificateListItemViewModel?>(null);

        public Task<StudentCertificateDetailsViewModel?> GetStudentCertificateDetailsAsync(int certificateId, string userId) =>
            Task.FromResult<StudentCertificateDetailsViewModel?>(null);
    }

    private sealed class StubUrlHelper : IUrlHelper
    {
        public ActionContext ActionContext { get; } = new();
        public UrlActionContext? LastActionContext { get; private set; }
        public string? LastCheckedUrl { get; private set; }
        public bool LastIsLocal { get; private set; }

        public string? Action(UrlActionContext actionContext)
        {
            LastActionContext = actionContext;
            var searchTerm = actionContext.Values?.GetType().GetProperty("searchTerm")?.GetValue(actionContext.Values);
            return searchTerm is null
                ? "/Certificates"
                : $"/Certificates?searchTerm={searchTerm}";
        }

        public string? Content(string? contentPath) => contentPath;

        public bool IsLocalUrl(string? url)
        {
            LastCheckedUrl = url;
            LastIsLocal = !string.IsNullOrEmpty(url)
                && url.StartsWith("/", StringComparison.Ordinal)
                && !url.StartsWith("//", StringComparison.Ordinal);
            return LastIsLocal;
        }

        public string? Link(string? routeName, object? values) => null;
        public string? RouteUrl(UrlRouteContext routeContext) => null;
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

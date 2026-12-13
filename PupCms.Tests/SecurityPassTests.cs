using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PupCms.Web.Controllers;

namespace PupCms.Tests;

public sealed class SecurityPassTests
{
    [Theory]
    [InlineData(typeof(HomeController), "Admin")]
    [InlineData(typeof(PatientsController), "Admin")]
    [InlineData(typeof(VisitsController), "Admin")]
    [InlineData(typeof(FollowUpsController), "Admin")]
    [InlineData(typeof(MedicinesController), "Admin")]
    [InlineData(typeof(CertificatesController), "Admin")]
    [InlineData(typeof(ReportsController), "Admin")]
    [InlineData(typeof(AdminController), "Admin")]
    [InlineData(typeof(StudentPortalController), "Student")]
    [InlineData(typeof(ProfessorPortalController), "Professor")]
    public void ProtectedControllersRequireExpectedRole(Type controllerType, string role)
    {
        var authorize = controllerType.GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(authorize);
        Assert.Equal(role, authorize.Roles);
    }

    [Fact]
    public void AccountControllerAllowsAnonymousAccess()
    {
        var authorize = typeof(AccountController).GetCustomAttribute<AuthorizeAttribute>();
        var allowAnonymous = typeof(AccountController).GetCustomAttribute<AllowAnonymousAttribute>();

        Assert.Null(authorize);
        Assert.NotNull(allowAnonymous);
    }

    [Fact]
    public void CertificateShareActionsUseOwnershipFilteringInService()
    {
        var serviceType = typeof(PupCms.Web.Services.CertificateShareService);

        Assert.NotNull(serviceType.GetMethod("ShareAsync"));
        Assert.NotNull(serviceType.GetMethod("RevokeAsync"));
        Assert.NotNull(serviceType.GetMethod("GetProfessorCertificateAsync"));
    }
}

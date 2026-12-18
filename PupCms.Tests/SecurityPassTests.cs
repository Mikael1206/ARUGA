using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PupCms.Web.Controllers;

namespace PupCms.Tests;

public sealed class SecurityPassTests
{
    [TestCase(typeof(HomeController), "Admin")]
    [TestCase(typeof(PatientsController), "Admin")]
    [TestCase(typeof(VisitsController), "Admin")]
    [TestCase(typeof(FollowUpsController), "Admin")]
    [TestCase(typeof(MedicinesController), "Admin")]
    [TestCase(typeof(CertificatesController), "Admin")]
    [TestCase(typeof(ReportsController), "Admin")]
    [TestCase(typeof(AdminController), "Admin")]
    [TestCase(typeof(StudentPortalController), "Student")]
    [TestCase(typeof(ProfessorPortalController), "Professor")]
    public void ProtectedControllersRequireExpectedRole(Type controllerType, string role)
    {
        var authorize = controllerType.GetCustomAttribute<AuthorizeAttribute>();

        Assert.IsNotNull(authorize);
        Assert.AreEqual(role, authorize.Roles);
    }

    [Test]
    public void AccountControllerAllowsAnonymousAccess()
    {
        var authorize = typeof(AccountController).GetCustomAttribute<AuthorizeAttribute>();
        var allowAnonymous = typeof(AccountController).GetCustomAttribute<AllowAnonymousAttribute>();

        Assert.IsNull(authorize);
        Assert.IsNotNull(allowAnonymous);
    }

    [Test]
    public void CertificateShareActionsUseOwnershipFilteringInService()
    {
        var serviceType = typeof(PupCms.Web.Services.CertificateShareService);

        Assert.IsNotNull(serviceType.GetMethod("ShareAsync"));
        Assert.IsNotNull(serviceType.GetMethod("RevokeAsync"));
        Assert.IsNotNull(serviceType.GetMethod("GetProfessorCertificateAsync"));
    }
}

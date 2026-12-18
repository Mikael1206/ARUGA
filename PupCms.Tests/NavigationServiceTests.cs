using PupCms.Web.Models;
using PupCms.Web.Services;

namespace PupCms.Tests;

public sealed class NavigationServiceTests
{
    [Test]
    public void MedicalCertificatesMenuItemIsAdminOnly()
    {
        var navigation = new NavigationService();

        Assert.IsTrue(navigation.GetMenuItems(AppRoles.Admin).Any(item => item.Text == "Medical Certificates"
                && item.Controller == "Certificates"
                && item.Action == "Index"));
        Assert.IsFalse(navigation.GetMenuItems(AppRoles.Student).Any(item => item.Text == "Medical Certificates"));
        Assert.IsFalse(navigation.GetMenuItems(AppRoles.Professor).Any(item => item.Text == "Medical Certificates"));
    }
}

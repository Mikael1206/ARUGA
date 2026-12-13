using PupCms.Web.Models;
using PupCms.Web.Services;

namespace PupCms.Tests;

public sealed class NavigationServiceTests
{
    [Fact]
    public void MedicalCertificatesMenuItemIsAdminOnly()
    {
        var navigation = new NavigationService();

        Assert.Contains(
            navigation.GetMenuItems(AppRoles.Admin),
            item => item.Text == "Medical Certificates"
                && item.Controller == "Certificates"
                && item.Action == "Index");
        Assert.DoesNotContain(
            navigation.GetMenuItems(AppRoles.Student),
            item => item.Text == "Medical Certificates");
        Assert.DoesNotContain(
            navigation.GetMenuItems(AppRoles.Professor),
            item => item.Text == "Medical Certificates");
    }
}

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace PupCms.Web.Models;

public class ApplicationUser : IdentityUser
{
    [Required]
    [StringLength(200)]
    public string FullName { get; set; } = string.Empty;

    public bool IsApproved { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

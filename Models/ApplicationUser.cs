using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace BarangaySystem.Models;

/// <summary>
/// Application user account extending ASP.NET Core Identity.
/// </summary>
public class ApplicationUser : IdentityUser
{
    [Column("full_name"), Required, MaxLength(120)]
    public string FullName { get; set; } = "";

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

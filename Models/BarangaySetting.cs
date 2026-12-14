using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarangaySystem.Models;

/// <summary>
/// Single-row configuration for barangay identity, fees, and office hours.
/// </summary>
[Table("barangay_settings")]
public class BarangaySetting
{
    [Column("id")]
    public int Id { get; set; }

    [Required, MaxLength(120)]
    [Column("barangay_name")]
    public string BarangayName { get; set; } = "";

    [Required, MaxLength(120)]
    [Column("municipality")]
    public string Municipality { get; set; } = "";

    [Required, MaxLength(120)]
    [Column("province")]
    public string Province { get; set; } = "";

    [MaxLength(40)]
    [Column("contact_number")]
    public string ContactNumber { get; set; } = "";

    [EmailAddress, MaxLength(120)]
    [Column("email")]
    public string Email { get; set; } = "";

    [MaxLength(120)]
    [Column("office_hours")]
    public string OfficeHours { get; set; } = "";

    [Range(0, 10000)]
    [Column("clearance_fee")]
    public decimal ClearanceFee { get; set; }

    [Range(0, 10000)]
    [Column("residency_fee")]
    public decimal ResidencyFee { get; set; }

    [Range(0, 10000)]
    [Column("indigency_fee")]
    public decimal IndigencyFee { get; set; }

    [Range(1, 24)]
    [Column("default_validity_months")]
    public int DefaultValidityMonths { get; set; } = 6;

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

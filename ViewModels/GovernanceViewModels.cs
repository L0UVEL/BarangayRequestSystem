using System.ComponentModel.DataAnnotations;
using BarangaySystem.Models;

namespace BarangaySystem.ViewModels;

public class OfficialFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Full name is required.")]
    [MaxLength(120)]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "Position is required.")]
    [MaxLength(80)]
    public string Position { get; set; } = "";

    [MaxLength(100)]
    public string Committee { get; set; } = "";

    [Required(ErrorMessage = "Term start date is required.")]
    [DataType(DataType.Date)]
    public DateOnly? TermStart { get; set; }

    [DataType(DataType.Date)]
    public DateOnly? TermEnd { get; set; }

    public bool IsActive { get; set; } = true;

    [Range(0, 100, ErrorMessage = "Display order must be between 0 and 100.")]
    public int DisplayOrder { get; set; } = 1;
}

public class AnnouncementIndexViewModel
{
    public string? Search { get; set; }
    public string? CategoryFilter { get; set; }
    public List<Announcement> Announcements { get; set; } = [];
}

public class AnnouncementFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Title is required.")]
    [MaxLength(160)]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Announcement content is required.")]
    public string Content { get; set; } = "";

    [Required(ErrorMessage = "Category is required.")]
    [MaxLength(40)]
    public string Category { get; set; } = "General";

    public bool IsPinned { get; set; }

    [DataType(DataType.Date)]
    public DateOnly? ExpiresAt { get; set; }
}

public class BarangaySettingViewModel
{
    [Required(ErrorMessage = "Barangay name is required.")]
    [MaxLength(120)]
    public string BarangayName { get; set; } = "";

    [Required(ErrorMessage = "Municipality or city is required.")]
    [MaxLength(120)]
    public string Municipality { get; set; } = "";

    [Required(ErrorMessage = "Province is required.")]
    [MaxLength(120)]
    public string Province { get; set; } = "";

    [MaxLength(40)]
    public string ContactNumber { get; set; } = "";

    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [MaxLength(120)]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Office hours are required.")]
    [MaxLength(120)]
    public string OfficeHours { get; set; } = "";

    [Range(0, 10000, ErrorMessage = "Fee must be between 0 and 10,000.")]
    public decimal ClearanceFee { get; set; }

    [Range(0, 10000, ErrorMessage = "Fee must be between 0 and 10,000.")]
    public decimal ResidencyFee { get; set; }

    [Range(0, 10000, ErrorMessage = "Fee must be between 0 and 10,000.")]
    public decimal IndigencyFee { get; set; }

    [Range(1, 24, ErrorMessage = "Validity months must be between 1 and 24.")]
    public int DefaultValidityMonths { get; set; } = 6;
}

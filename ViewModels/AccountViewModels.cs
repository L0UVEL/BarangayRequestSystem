using System.ComponentModel.DataAnnotations;
using BarangaySystem.Models;

namespace BarangaySystem.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "Email address is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Password is required.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}

public class RegisterViewModel
{
    [Required(ErrorMessage = "Email address is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [MaxLength(150)]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Password is required.")]
    [MinLength(8, ErrorMessage = "Password must be at least 8 characters.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Please confirm your password.")]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = "";

    [Required(ErrorMessage = "First name is required.")]
    [MaxLength(60)]
    public string FirstName { get; set; } = "";

    [MaxLength(60)]
    public string MiddleName { get; set; } = "";

    [Required(ErrorMessage = "Last name is required.")]
    [MaxLength(60)]
    public string LastName { get; set; } = "";

    [MaxLength(20)]
    public string Suffix { get; set; } = "";

    [Required(ErrorMessage = "Birthdate is required.")]
    [DataType(DataType.Date)]
    public DateOnly? BirthDate { get; set; }

    [Required(ErrorMessage = "Sex is required.")]
    [MaxLength(15)]
    public string Sex { get; set; } = "";

    [Required(ErrorMessage = "Civil status is required.")]
    [MaxLength(25)]
    public string CivilStatus { get; set; } = "";

    [Required(ErrorMessage = "Please select your purok.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select your purok.")]
    public int PurokId { get; set; }

    [MaxLength(25)]
    public string ContactNumber { get; set; } = "";

    [MaxLength(80)]
    public string Occupation { get; set; } = "";

    [Range(typeof(bool), "true", "true", ErrorMessage = "You must agree to the Data Privacy Notice (RA 10173) to create an account.")]
    public bool PrivacyConsentGiven { get; set; }

    public List<Purok> Puroks { get; set; } = [];
}

public class AdminUserRowViewModel
{
    public string Id { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Role { get; set; } = "";
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

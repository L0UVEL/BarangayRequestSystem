using System.ComponentModel.DataAnnotations;
using BarangaySystem.Models;

namespace BarangaySystem.ViewModels;

public class ResidentIndexViewModel
{
    public string? Search { get; set; }
    public int? PurokId { get; set; }
    public string? VerifiedFilter { get; set; }
    public List<Purok> Puroks { get; set; } = [];
    public List<Resident> Residents { get; set; } = [];
}

public class ResidentFormViewModel
{
    public int Id { get; set; }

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

    [Required(ErrorMessage = "Please select a purok.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select a purok.")]
    public int PurokId { get; set; }

    public int? HouseholdId { get; set; }

    [MaxLength(25)]
    public string ContactNumber { get; set; } = "";

    [MaxLength(80)]
    public string Occupation { get; set; } = "";

    public bool IsVoter { get; set; }
    public bool IsPwd { get; set; }
    public bool IsSoloParent { get; set; }
    public bool IsVerified { get; set; } = true;

    public List<Purok> Puroks { get; set; } = [];
    public List<Household> Households { get; set; } = [];
}

public class HouseholdIndexViewModel
{
    public string? Search { get; set; }
    public int? PurokId { get; set; }
    public List<Purok> Puroks { get; set; } = [];
    public List<Household> Households { get; set; } = [];
}

public class HouseholdFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Household code is required.")]
    [MaxLength(30)]
    public string HouseholdCode { get; set; } = "";

    [Required(ErrorMessage = "Please select a purok.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select a purok.")]
    public int PurokId { get; set; }

    [Required(ErrorMessage = "Address line is required.")]
    [MaxLength(200)]
    public string AddressLine { get; set; } = "";

    [Required(ErrorMessage = "Head of household is required.")]
    [MaxLength(120)]
    public string HeadName { get; set; } = "";

    public List<Purok> Puroks { get; set; } = [];
}

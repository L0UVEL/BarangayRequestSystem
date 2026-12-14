using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarangaySystem.Models;

/// <summary>
/// Barangay resident profile, optionally linked to an online Identity account.
/// </summary>
[Table("residents")]
public class Resident
{
    [Column("id")]
    public int Id { get; set; }

    [MaxLength(255)]
    [Column("user_id")]
    public string? UserId { get; set; }

    [Required]
    [Column("purok_id")]
    public int PurokId { get; set; }

    [Column("household_id")]
    public int? HouseholdId { get; set; }

    [Required, MaxLength(60)]
    [Column("first_name")]
    public string FirstName { get; set; } = "";

    [MaxLength(60)]
    [Column("middle_name")]
    public string MiddleName { get; set; } = "";

    [Required, MaxLength(60)]
    [Column("last_name")]
    public string LastName { get; set; } = "";

    [MaxLength(20)]
    [Column("suffix")]
    public string Suffix { get; set; } = "";

    [Required]
    [Column("birth_date")]
    public DateOnly BirthDate { get; set; }

    [Required, MaxLength(15)]
    [Column("sex")]
    public string Sex { get; set; } = "";

    [Required, MaxLength(25)]
    [Column("civil_status")]
    public string CivilStatus { get; set; } = "";

    [MaxLength(25)]
    [Column("contact_number")]
    public string ContactNumber { get; set; } = "";

    [MaxLength(80)]
    [Column("occupation")]
    public string Occupation { get; set; } = "";

    [Column("is_voter")]
    public bool IsVoter { get; set; }

    [Column("is_pwd")]
    public bool IsPwd { get; set; }

    [Column("is_solo_parent")]
    public bool IsSoloParent { get; set; }

    [Column("is_verified")]
    public bool IsVerified { get; set; }

    [Column("privacy_consent_given")]
    public bool PrivacyConsentGiven { get; set; }

    [Column("privacy_consent_at")]
    public DateTime? PrivacyConsentAt { get; set; }

    [Column("is_archived")]
    public bool IsArchived { get; set; }

    [Column("archived_at")]
    public DateTime? ArchivedAt { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [NotMapped]
    public string FullName => string.Join(" ", new[]
    {
        FirstName,
        string.IsNullOrWhiteSpace(MiddleName) ? null : MiddleName,
        LastName,
        string.IsNullOrWhiteSpace(Suffix) ? null : Suffix
    }.Where(part => !string.IsNullOrWhiteSpace(part)));

    [NotMapped]
    public int Age
    {
        get
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var age = today.Year - BirthDate.Year;
            if (BirthDate > today.AddYears(-age))
            {
                age--;
            }
            return Math.Max(0, age);
        }
    }

    public ApplicationUser? User { get; set; }
    public Purok? Purok { get; set; }
    public Household? Household { get; set; }
    public ICollection<DocumentRequest> DocumentRequests { get; set; } = new List<DocumentRequest>();
}

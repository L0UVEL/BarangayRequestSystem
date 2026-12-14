using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarangaySystem.Models;

/// <summary>
/// Physical household grouped under a purok.
/// </summary>
[Table("households")]
public class Household
{
    [Column("id")]
    public int Id { get; set; }

    [Required, MaxLength(30)]
    [Column("household_code")]
    public string HouseholdCode { get; set; } = "";

    [Required]
    [Column("purok_id")]
    public int PurokId { get; set; }

    [Required, MaxLength(200)]
    [Column("address_line")]
    public string AddressLine { get; set; } = "";

    [Required, MaxLength(120)]
    [Column("head_name")]
    public string HeadName { get; set; } = "";

    [Column("is_archived")]
    public bool IsArchived { get; set; }

    [Column("archived_at")]
    public DateTime? ArchivedAt { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Purok? Purok { get; set; }
    public ICollection<Resident> Residents { get; set; } = new List<Resident>();
}

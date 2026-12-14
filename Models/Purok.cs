using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarangaySystem.Models;

/// <summary>
/// Barangay subdivision (e.g., Purok 1 to Purok 7).
/// </summary>
[Table("puroks")]
public class Purok
{
    [Column("id")]
    public int Id { get; set; }

    [Required, MaxLength(60)]
    [Column("name")]
    public string Name { get; set; } = "";

    [MaxLength(200)]
    [Column("description")]
    public string Description { get; set; } = "";

    [Column("is_archived")]
    public bool IsArchived { get; set; }

    [Column("archived_at")]
    public DateTime? ArchivedAt { get; set; }

    public ICollection<Household> Households { get; set; } = new List<Household>();
    public ICollection<Resident> Residents { get; set; } = new List<Resident>();
}

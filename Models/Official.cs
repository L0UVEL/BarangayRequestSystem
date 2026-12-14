using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarangaySystem.Models;

/// <summary>
/// Elected or appointed barangay official used for public directory and certificate signatories.
/// </summary>
[Table("officials")]
public class Official
{
    [Column("id")]
    public int Id { get; set; }

    [Required, MaxLength(120)]
    [Column("full_name")]
    public string FullName { get; set; } = "";

    [Required, MaxLength(80)]
    [Column("position")]
    public string Position { get; set; } = "";

    [MaxLength(100)]
    [Column("committee")]
    public string Committee { get; set; } = "";

    [Required]
    [Column("term_start")]
    public DateOnly TermStart { get; set; }

    [Column("term_end")]
    public DateOnly? TermEnd { get; set; }

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    [Column("display_order")]
    public int DisplayOrder { get; set; }

    [Column("is_archived")]
    public bool IsArchived { get; set; }

    [Column("archived_at")]
    public DateTime? ArchivedAt { get; set; }
}

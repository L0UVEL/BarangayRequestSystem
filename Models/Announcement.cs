using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarangaySystem.Models;

/// <summary>
/// Public barangay announcement shown on the service desk home page.
/// </summary>
[Table("announcements")]
public class Announcement
{
    [Column("id")]
    public int Id { get; set; }

    [Required, MaxLength(160)]
    [Column("title")]
    public string Title { get; set; } = "";

    [Required]
    [Column("content", TypeName = "text")]
    public string Content { get; set; } = "";

    [Required, MaxLength(40)]
    [Column("category")]
    public string Category { get; set; } = "General";

    [Column("is_pinned")]
    public bool IsPinned { get; set; }

    [Column("published_at")]
    public DateTime PublishedAt { get; set; } = DateTime.UtcNow;

    [Column("expires_at")]
    public DateTime? ExpiresAt { get; set; }

    [MaxLength(255)]
    [Column("created_by_user_id")]
    public string? CreatedByUserId { get; set; }

    [Column("is_archived")]
    public bool IsArchived { get; set; }

    [Column("archived_at")]
    public DateTime? ArchivedAt { get; set; }

    public ApplicationUser? CreatedByUser { get; set; }
}

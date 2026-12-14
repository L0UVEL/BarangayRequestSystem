using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarangaySystem.Models;

/// <summary>
/// Document request for Barangay Clearance, Certificate of Residency, or Certificate of Indigency.
/// </summary>
[Table("document_requests")]
public class DocumentRequest
{
    [Column("id")]
    public int Id { get; set; }

    [Required, MaxLength(30)]
    [Column("tracking_number")]
    public string TrackingNumber { get; set; } = "";

    [Required]
    [Column("resident_id")]
    public int ResidentId { get; set; }

    [Required, MaxLength(50)]
    [Column("document_type")]
    public string DocumentType { get; set; } = "";

    [Required, MaxLength(200)]
    [Column("purpose")]
    public string Purpose { get; set; } = "";

    [Required, MaxLength(20)]
    [Column("status")]
    public string Status { get; set; } = "Pending";

    [Column("fee_amount")]
    public decimal FeeAmount { get; set; }

    [MaxLength(40)]
    [Column("or_number")]
    public string OrNumber { get; set; } = "";

    [MaxLength(300)]
    [Column("remarks")]
    public string Remarks { get; set; } = "";

    [MaxLength(300)]
    [Column("rejection_reason")]
    public string RejectionReason { get; set; } = "";

    [MaxLength(255)]
    [Column("processed_by_user_id")]
    public string? ProcessedByUserId { get; set; }

    [MaxLength(120)]
    [Column("signatory_name")]
    public string SignatoryName { get; set; } = "";

    [MaxLength(80)]
    [Column("signatory_title")]
    public string SignatoryTitle { get; set; } = "";

    [Column("requested_at")]
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;

    [Column("approved_at")]
    public DateTime? ApprovedAt { get; set; }

    [Column("released_at")]
    public DateTime? ReleasedAt { get; set; }

    [Column("valid_until")]
    public DateOnly? ValidUntil { get; set; }

    [Column("is_archived")]
    public bool IsArchived { get; set; }

    [Column("archived_at")]
    public DateTime? ArchivedAt { get; set; }

    public Resident? Resident { get; set; }
    public ApplicationUser? ProcessedByUser { get; set; }
}

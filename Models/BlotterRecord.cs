using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarangaySystem.Models;

/// <summary>
/// Confidential barangay blotter entry accessible only to Admin and Staff.
/// </summary>
[Table("blotter_records")]
public class BlotterRecord
{
    [Column("id")]
    public int Id { get; set; }

    [Required, MaxLength(30)]
    [Column("case_number")]
    public string CaseNumber { get; set; } = "";

    [Required]
    [Column("incident_date")]
    public DateTime IncidentDate { get; set; }

    [Required, MaxLength(200)]
    [Column("incident_location")]
    public string IncidentLocation { get; set; } = "";

    [Column("complainant_resident_id")]
    public int? ComplainantResidentId { get; set; }

    [Required, MaxLength(120)]
    [Column("complainant_name")]
    public string ComplainantName { get; set; } = "";

    [Column("respondent_resident_id")]
    public int? RespondentResidentId { get; set; }

    [Required, MaxLength(120)]
    [Column("respondent_name")]
    public string RespondentName { get; set; } = "";

    [Required]
    [Column("narrative", TypeName = "text")]
    public string Narrative { get; set; } = "";

    [Required, MaxLength(30)]
    [Column("status")]
    public string Status { get; set; } = "Open";

    [Column("resolution_notes", TypeName = "text")]
    public string ResolutionNotes { get; set; } = "";

    [MaxLength(255)]
    [Column("recorded_by_user_id")]
    public string? RecordedByUserId { get; set; }

    [Column("is_archived")]
    public bool IsArchived { get; set; }

    [Column("archived_at")]
    public DateTime? ArchivedAt { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Resident? ComplainantResident { get; set; }
    public Resident? RespondentResident { get; set; }
    public ApplicationUser? RecordedByUser { get; set; }
}

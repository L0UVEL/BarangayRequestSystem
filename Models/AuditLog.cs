using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarangaySystem.Models;

/// <summary>
/// Append-only audit trail for accountability and RA 10173 compliance.
/// </summary>
[Table("audit_logs")]
public class AuditLog
{
    [Column("id")]
    public long Id { get; set; }

    [MaxLength(255)]
    [Column("user_id")]
    public string? UserId { get; set; }

    [MaxLength(150)]
    [Column("user_email")]
    public string UserEmail { get; set; } = "";

    [Required, MaxLength(60)]
    [Column("action")]
    public string Action { get; set; } = "";

    [Required, MaxLength(60)]
    [Column("entity_name")]
    public string EntityName { get; set; } = "";

    [Required, MaxLength(50)]
    [Column("entity_id")]
    public string EntityId { get; set; } = "";

    [MaxLength(500)]
    [Column("details")]
    public string Details { get; set; } = "";

    [MaxLength(45)]
    [Column("ip_address")]
    public string IpAddress { get; set; } = "";

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ApplicationUser? User { get; set; }
}

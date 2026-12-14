using BarangaySystem.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BarangaySystem.Data;

/// <summary>
/// Primary EF Core database context combining ASP.NET Core Identity and barangay records.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Purok> Puroks { get; set; }
    public DbSet<Household> Households { get; set; }
    public DbSet<Resident> Residents { get; set; }
    public DbSet<Official> Officials { get; set; }
    public DbSet<DocumentRequest> DocumentRequests { get; set; }
    public DbSet<BlotterRecord> BlotterRecords { get; set; }
    public DbSet<Announcement> Announcements { get; set; }
    public DbSet<AuditLog> AuditLogs { get; set; }
    public DbSet<BarangaySetting> BarangaySettings { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Unique constraints
        builder.Entity<Purok>()
            .HasIndex(p => p.Name)
            .IsUnique();

        builder.Entity<Household>()
            .HasIndex(h => h.HouseholdCode)
            .IsUnique();

        builder.Entity<Resident>()
            .HasIndex(r => r.UserId)
            .IsUnique();

        builder.Entity<DocumentRequest>()
            .HasIndex(d => d.TrackingNumber)
            .IsUnique();

        builder.Entity<BlotterRecord>()
            .HasIndex(b => b.CaseNumber)
            .IsUnique();

        // Decimal precision for currency amounts
        builder.Entity<DocumentRequest>()
            .Property(d => d.FeeAmount)
            .HasPrecision(10, 2);

        builder.Entity<BarangaySetting>(entity =>
        {
            entity.Property(s => s.ClearanceFee).HasPrecision(10, 2);
            entity.Property(s => s.ResidencyFee).HasPrecision(10, 2);
            entity.Property(s => s.IndigencyFee).HasPrecision(10, 2);
        });

        // Explicit foreign keys and delete behaviors
        builder.Entity<Household>()
            .HasOne(h => h.Purok)
            .WithMany(p => p.Households)
            .HasForeignKey(h => h.PurokId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Resident>()
            .HasOne(r => r.Purok)
            .WithMany(p => p.Residents)
            .HasForeignKey(r => r.PurokId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Resident>()
            .HasOne(r => r.Household)
            .WithMany(h => h.Residents)
            .HasForeignKey(r => r.HouseholdId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Resident>()
            .HasOne(r => r.User)
            .WithOne()
            .HasForeignKey<Resident>(r => r.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<DocumentRequest>()
            .HasOne(d => d.Resident)
            .WithMany(r => r.DocumentRequests)
            .HasForeignKey(d => d.ResidentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<DocumentRequest>()
            .HasOne(d => d.ProcessedByUser)
            .WithMany()
            .HasForeignKey(d => d.ProcessedByUserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<BlotterRecord>()
            .HasOne(b => b.ComplainantResident)
            .WithMany()
            .HasForeignKey(b => b.ComplainantResidentId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<BlotterRecord>()
            .HasOne(b => b.RespondentResident)
            .WithMany()
            .HasForeignKey(b => b.RespondentResidentId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<BlotterRecord>()
            .HasOne(b => b.RecordedByUser)
            .WithMany()
            .HasForeignKey(b => b.RecordedByUserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Announcement>()
            .HasOne(a => a.CreatedByUser)
            .WithMany()
            .HasForeignKey(a => a.CreatedByUserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<AuditLog>()
            .HasOne(l => l.User)
            .WithMany()
            .HasForeignKey(l => l.UserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

using BarangaySystem.Data;
using BarangaySystem.Models;
using Microsoft.EntityFrameworkCore;

namespace BarangaySystem.Services;

/// <summary>
/// Handles fee lookup, tracking number generation, and active signatory resolution for document requests.
/// </summary>
public class DocumentRequestService(AppDbContext db)
{
    public async Task<BarangaySetting> GetSettingsAsync()
    {
        var settings = await db.BarangaySettings.OrderBy(s => s.Id).FirstOrDefaultAsync();
        return settings ?? new BarangaySetting
        {
            BarangayName = "Barangay San Isidro",
            Municipality = "City of San Fernando",
            Province = "Pampanga",
            ContactNumber = "(045) 555-0192",
            Email = "hall@sanisidro.test",
            OfficeHours = "Mon-Fri, 8:00 AM-5:00 PM",
            ClearanceFee = 50.00m,
            ResidencyFee = 30.00m,
            IndigencyFee = 0.00m,
            DefaultValidityMonths = 6
        };
    }

    public decimal GetDefaultFee(string documentType, BarangaySetting settings) => documentType switch
    {
        "Barangay Clearance" => settings.ClearanceFee,
        "Certificate of Residency" => settings.ResidencyFee,
        "Certificate of Indigency" => settings.IndigencyFee,
        _ => 0.00m
    };

    public async Task<string> GenerateTrackingNumberAsync()
    {
        var year = DateTime.UtcNow.Year;
        var prefix = $"REQ-{year}-";

        var existingCodes = await db.DocumentRequests
            .Where(d => d.TrackingNumber.StartsWith(prefix))
            .Select(d => d.TrackingNumber)
            .ToListAsync();

        var maxNumber = 0;
        foreach (var code in existingCodes)
        {
            if (code.Length > prefix.Length && int.TryParse(code[prefix.Length..], out var number))
            {
                if (number > maxNumber)
                {
                    maxNumber = number;
                }
            }
        }

        return $"{prefix}{maxNumber + 1:D4}";
    }

    public async Task<(string Name, string Title)> GetActiveSignatoryAsync()
    {
        var officials = await db.Officials
            .Where(o => !o.IsArchived && o.IsActive)
            .OrderBy(o => o.DisplayOrder)
            .ToListAsync();

        var punong = officials.FirstOrDefault(o =>
            o.Position.Contains("Punong Barangay", StringComparison.OrdinalIgnoreCase));

        var selected = punong ?? officials.FirstOrDefault();
        if (selected != null)
        {
            return (selected.FullName, selected.Position);
        }

        return ("Hon. Punong Barangay", "Punong Barangay");
    }

    public async Task<string> GetActiveSecretaryNameAsync()
    {
        var secretary = await db.Officials
            .Where(o => !o.IsArchived && o.IsActive && o.Position.Contains("Secretary"))
            .OrderBy(o => o.DisplayOrder)
            .FirstOrDefaultAsync();

        return secretary?.FullName ?? "Barangay Secretary";
    }

    public static string BuildMonogram(string barangayName)
    {
        var initials = barangayName
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(w => char.IsLetterOrDigit(w[0]))
            .Select(w => char.ToUpperInvariant(w[0]))
            .Take(3)
            .ToArray();

        return initials.Length > 0 ? new string(initials) : "BRG";
    }
}

using System.Security.Claims;
using BarangaySystem.Data;
using BarangaySystem.Models;

namespace BarangaySystem.Services;

/// <summary>
/// Records append-only audit log entries for accountability and RA 10173 compliance.
/// </summary>
public class AuditService(AppDbContext db)
{
    public async Task LogAsync(
        string action,
        string entityName,
        string entityId,
        string details,
        HttpContext httpContext,
        string? overrideUserId = null,
        string? overrideEmail = null)
    {
        var userId = overrideUserId ?? httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var userEmail = overrideEmail
            ?? httpContext.User.FindFirstValue(ClaimTypes.Email)
            ?? httpContext.User.Identity?.Name
            ?? "";
        var ipAddress = httpContext.Connection.RemoteIpAddress?.ToString() ?? "";

        var entry = new AuditLog
        {
            UserId = string.IsNullOrWhiteSpace(userId) ? null : userId,
            UserEmail = Truncate(userEmail, 150),
            Action = Truncate(action, 60),
            EntityName = Truncate(entityName, 60),
            EntityId = Truncate(entityId, 50),
            Details = Truncate(details, 500),
            IpAddress = Truncate(ipAddress, 45),
            CreatedAt = DateTime.UtcNow
        };

        db.AuditLogs.Add(entry);
        await db.SaveChangesAsync();
    }

    private static string Truncate(string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value))
        {
            return "";
        }

        return value.Length <= maxLength ? value : value[..maxLength];
    }
}

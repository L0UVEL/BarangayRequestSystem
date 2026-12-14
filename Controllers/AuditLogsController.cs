using BarangaySystem.Data;
using BarangaySystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarangaySystem.Controllers;

[Authorize(Roles = "Admin")]
public class AuditLogsController(AppDbContext db) : Controller
{
    private const int PageSize = 30;

    [HttpGet("/admin/audit-logs")]
    public async Task<IActionResult> Index(string? search, string? actionFilter, int page = 1)
    {
        if (page < 1)
        {
            page = 1;
        }

        var query = db.AuditLogs.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(l =>
                l.UserEmail.Contains(term) ||
                l.EntityName.Contains(term) ||
                l.EntityId.Contains(term) ||
                l.Details.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(actionFilter))
        {
            query = query.Where(l => l.Action == actionFilter);
        }

        var totalCount = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
        if (page > totalPages)
        {
            page = totalPages;
        }

        var logs = await query
            .OrderByDescending(l => l.CreatedAt)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        var availableActions = await db.AuditLogs
            .Select(l => l.Action)
            .Distinct()
            .OrderBy(a => a)
            .ToListAsync();

        var vm = new AuditLogIndexViewModel
        {
            Search = search?.Trim(),
            ActionFilter = actionFilter,
            AvailableActions = availableActions,
            Page = page,
            TotalPages = totalPages,
            TotalCount = totalCount,
            Logs = logs
        };

        return View(vm);
    }
}

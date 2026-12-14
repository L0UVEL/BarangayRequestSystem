using System.Security.Claims;
using BarangaySystem.Data;
using BarangaySystem.Models;
using BarangaySystem.Services;
using BarangaySystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarangaySystem.Controllers;

[Authorize(Roles = "Admin,Staff")]
public class AnnouncementsController(AppDbContext db, AuditService audit) : Controller
{
    private static readonly string[] AllowedCategories = ["General", "Health", "Assembly", "Advisory"];

    [HttpGet("/staff/announcements")]
    public async Task<IActionResult> Index(string? search, string? category)
    {
        var query = db.Announcements
            .Where(a => !a.IsArchived)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(a => a.Title.Contains(term) || a.Content.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(a => a.Category == category);
        }

        var vm = new AnnouncementIndexViewModel
        {
            Search = search?.Trim(),
            CategoryFilter = category,
            Announcements = await query
                .OrderByDescending(a => a.IsPinned)
                .ThenByDescending(a => a.PublishedAt)
                .ToListAsync()
        };

        return View(vm);
    }

    [HttpGet("/staff/announcements/new")]
    public IActionResult New()
    {
        return View(new AnnouncementFormViewModel());
    }

    [HttpPost("/staff/announcements"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AnnouncementFormViewModel model)
    {
        if (!AllowedCategories.Contains(model.Category))
        {
            ModelState.AddModelError(nameof(model.Category), "Please select a valid category.");
        }

        if (!ModelState.IsValid)
        {
            return View("New", model);
        }

        var item = new Announcement
        {
            Title = model.Title.Trim(),
            Content = model.Content.Trim(),
            Category = model.Category,
            IsPinned = model.IsPinned,
            PublishedAt = DateTime.UtcNow,
            ExpiresAt = model.ExpiresAt.HasValue
                ? model.ExpiresAt.Value.ToDateTime(new TimeOnly(23, 59, 59), DateTimeKind.Utc)
                : null,
            CreatedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)
        };

        db.Announcements.Add(item);
        await db.SaveChangesAsync();

        await audit.LogAsync(
            "CreateAnnouncement",
            "Announcement",
            item.Id.ToString(),
            $"Published announcement: {item.Title}",
            HttpContext);

        TempData["message"] = "Announcement published.";
        return Redirect("/staff/announcements");
    }

    [HttpGet("/staff/announcements/{id:int}/edit")]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await db.Announcements
            .FirstOrDefaultAsync(a => a.Id == id && !a.IsArchived);

        if (item == null)
        {
            TempData["message"] = "Announcement not found.";
            return Redirect("/staff/announcements");
        }

        var vm = new AnnouncementFormViewModel
        {
            Id = item.Id,
            Title = item.Title,
            Content = item.Content,
            Category = item.Category,
            IsPinned = item.IsPinned,
            ExpiresAt = item.ExpiresAt.HasValue ? DateOnly.FromDateTime(item.ExpiresAt.Value) : null
        };

        return View(vm);
    }

    [HttpPost("/staff/announcements/{id:int}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, AnnouncementFormViewModel model)
    {
        var item = await db.Announcements
            .FirstOrDefaultAsync(a => a.Id == id && !a.IsArchived);

        if (item == null)
        {
            TempData["message"] = "Announcement not found.";
            return Redirect("/staff/announcements");
        }

        model.Id = id;
        if (!AllowedCategories.Contains(model.Category))
        {
            ModelState.AddModelError(nameof(model.Category), "Please select a valid category.");
        }

        if (!ModelState.IsValid)
        {
            return View("Edit", model);
        }

        item.Title = model.Title.Trim();
        item.Content = model.Content.Trim();
        item.Category = model.Category;
        item.IsPinned = model.IsPinned;
        item.ExpiresAt = model.ExpiresAt.HasValue
            ? model.ExpiresAt.Value.ToDateTime(new TimeOnly(23, 59, 59), DateTimeKind.Utc)
            : null;

        await db.SaveChangesAsync();

        await audit.LogAsync(
            "UpdateAnnouncement",
            "Announcement",
            item.Id.ToString(),
            $"Updated announcement: {item.Title}",
            HttpContext);

        TempData["message"] = "Announcement updated.";
        return Redirect("/staff/announcements");
    }

    [HttpPost("/staff/announcements/{id:int}/toggle-pin"), ValidateAntiForgeryToken]
    public async Task<IActionResult> TogglePin(int id)
    {
        var item = await db.Announcements
            .FirstOrDefaultAsync(a => a.Id == id && !a.IsArchived);

        if (item == null)
        {
            TempData["message"] = "Announcement not found.";
            return Redirect("/staff/announcements");
        }

        item.IsPinned = !item.IsPinned;
        await db.SaveChangesAsync();

        await audit.LogAsync(
            "TogglePinAnnouncement",
            "Announcement",
            item.Id.ToString(),
            $"Set IsPinned={item.IsPinned} for {item.Title}",
            HttpContext);

        TempData["message"] = item.IsPinned ? "Announcement pinned to top." : "Announcement unpinned.";
        return Redirect("/staff/announcements");
    }

    [HttpPost("/staff/announcements/{id:int}/archive"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive(int id)
    {
        var item = await db.Announcements
            .FirstOrDefaultAsync(a => a.Id == id && !a.IsArchived);

        if (item == null)
        {
            TempData["message"] = "Announcement not found.";
            return Redirect("/staff/announcements");
        }

        item.IsArchived = true;
        item.ArchivedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        await audit.LogAsync(
            "ArchiveAnnouncement",
            "Announcement",
            item.Id.ToString(),
            $"Archived announcement: {item.Title}",
            HttpContext);

        TempData["message"] = "Announcement archived.";
        return Redirect("/staff/announcements");
    }
}

using BarangaySystem.Data;
using BarangaySystem.Models;
using BarangaySystem.Services;
using BarangaySystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarangaySystem.Controllers;

public class OfficialsController(AppDbContext db, AuditService audit) : Controller
{
    [AllowAnonymous]
    [HttpGet("/officials")]
    public async Task<IActionResult> Directory()
    {
        var officials = await db.Officials
            .Where(o => !o.IsArchived && o.IsActive)
            .OrderBy(o => o.DisplayOrder)
            .ThenBy(o => o.FullName)
            .ToListAsync();

        return View(officials);
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("/admin/officials")]
    public async Task<IActionResult> Index()
    {
        var officials = await db.Officials
            .Where(o => !o.IsArchived)
            .OrderBy(o => o.DisplayOrder)
            .ThenBy(o => o.FullName)
            .ToListAsync();

        return View(officials);
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("/admin/officials/new")]
    public async Task<IActionResult> New()
    {
        var maxOrder = await db.Officials
            .Where(o => !o.IsArchived)
            .Select(o => (int?)o.DisplayOrder)
            .MaxAsync() ?? 0;

        var vm = new OfficialFormViewModel
        {
            TermStart = DateOnly.FromDateTime(DateTime.Today),
            IsActive = true,
            DisplayOrder = maxOrder + 1
        };
        return View(vm);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("/admin/officials"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(OfficialFormViewModel model)
    {
        ValidateTermDates(model);
        if (!ModelState.IsValid)
        {
            return View("New", model);
        }

        var official = new Official
        {
            FullName = model.FullName.Trim(),
            Position = model.Position.Trim(),
            Committee = model.Committee.Trim(),
            TermStart = model.TermStart!.Value,
            TermEnd = model.TermEnd,
            IsActive = model.IsActive,
            DisplayOrder = model.DisplayOrder
        };

        db.Officials.Add(official);
        await db.SaveChangesAsync();

        await audit.LogAsync(
            "CreateOfficial",
            "Official",
            official.Id.ToString(),
            $"Added official {official.FullName} ({official.Position})",
            HttpContext);

        TempData["message"] = $"Official {official.FullName} added.";
        return Redirect("/admin/officials");
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("/admin/officials/{id:int}/edit")]
    public async Task<IActionResult> Edit(int id)
    {
        var official = await db.Officials
            .FirstOrDefaultAsync(o => o.Id == id && !o.IsArchived);

        if (official == null)
        {
            TempData["message"] = "Official record not found.";
            return Redirect("/admin/officials");
        }

        var vm = new OfficialFormViewModel
        {
            Id = official.Id,
            FullName = official.FullName,
            Position = official.Position,
            Committee = official.Committee,
            TermStart = official.TermStart,
            TermEnd = official.TermEnd,
            IsActive = official.IsActive,
            DisplayOrder = official.DisplayOrder
        };

        return View(vm);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("/admin/officials/{id:int}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, OfficialFormViewModel model)
    {
        var official = await db.Officials
            .FirstOrDefaultAsync(o => o.Id == id && !o.IsArchived);

        if (official == null)
        {
            TempData["message"] = "Official record not found.";
            return Redirect("/admin/officials");
        }

        model.Id = id;
        ValidateTermDates(model);
        if (!ModelState.IsValid)
        {
            return View("Edit", model);
        }

        official.FullName = model.FullName.Trim();
        official.Position = model.Position.Trim();
        official.Committee = model.Committee.Trim();
        official.TermStart = model.TermStart!.Value;
        official.TermEnd = model.TermEnd;
        official.IsActive = model.IsActive;
        official.DisplayOrder = model.DisplayOrder;

        await db.SaveChangesAsync();

        await audit.LogAsync(
            "UpdateOfficial",
            "Official",
            official.Id.ToString(),
            $"Updated official {official.FullName} ({official.Position})",
            HttpContext);

        TempData["message"] = $"Official {official.FullName} updated.";
        return Redirect("/admin/officials");
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("/admin/officials/{id:int}/archive"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive(int id)
    {
        var official = await db.Officials
            .FirstOrDefaultAsync(o => o.Id == id && !o.IsArchived);

        if (official == null)
        {
            TempData["message"] = "Official record not found.";
            return Redirect("/admin/officials");
        }

        official.IsArchived = true;
        official.ArchivedAt = DateTime.UtcNow;
        official.IsActive = false;
        await db.SaveChangesAsync();

        await audit.LogAsync(
            "ArchiveOfficial",
            "Official",
            official.Id.ToString(),
            $"Archived official {official.FullName}",
            HttpContext);

        TempData["message"] = $"Official {official.FullName} archived.";
        return Redirect("/admin/officials");
    }

    private void ValidateTermDates(OfficialFormViewModel model)
    {
        if (model.TermStart.HasValue && model.TermEnd.HasValue && model.TermEnd.Value < model.TermStart.Value)
        {
            ModelState.AddModelError(nameof(model.TermEnd), "Term end date cannot be earlier than term start date.");
        }
    }
}

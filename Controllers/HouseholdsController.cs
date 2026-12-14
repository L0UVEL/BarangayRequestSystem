using BarangaySystem.Data;
using BarangaySystem.Models;
using BarangaySystem.Services;
using BarangaySystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarangaySystem.Controllers;

[Authorize(Roles = "Admin,Staff")]
public class HouseholdsController(AppDbContext db, AuditService audit) : Controller
{
    [HttpGet("/staff/households")]
    public async Task<IActionResult> Index(string? search, int? purokId)
    {
        var query = db.Households
            .Include(h => h.Purok)
            .Include(h => h.Residents.Where(r => !r.IsArchived))
            .Where(h => !h.IsArchived)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(h =>
                h.HouseholdCode.Contains(term) ||
                h.HeadName.Contains(term) ||
                h.AddressLine.Contains(term));
        }

        if (purokId.HasValue && purokId.Value > 0)
        {
            query = query.Where(h => h.PurokId == purokId.Value);
        }

        var vm = new HouseholdIndexViewModel
        {
            Search = search?.Trim(),
            PurokId = purokId,
            Puroks = await GetActivePuroksAsync(),
            Households = await query.OrderBy(h => h.HouseholdCode).ToListAsync()
        };

        return View(vm);
    }

    [HttpGet("/staff/households/new")]
    public async Task<IActionResult> New()
    {
        var vm = new HouseholdFormViewModel
        {
            HouseholdCode = await SuggestNextCodeAsync(),
            Puroks = await GetActivePuroksAsync()
        };
        return View(vm);
    }

    [HttpPost("/staff/households"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(HouseholdFormViewModel model)
    {
        var code = model.HouseholdCode.Trim().ToUpperInvariant();
        if (await db.Households.AnyAsync(h => h.HouseholdCode.ToUpper() == code))
        {
            ModelState.AddModelError(nameof(model.HouseholdCode), $"Household code {code} already exists.");
        }

        if (!await db.Puroks.AnyAsync(p => p.Id == model.PurokId && !p.IsArchived))
        {
            ModelState.AddModelError(nameof(model.PurokId), "Selected purok is not valid.");
        }

        if (!ModelState.IsValid)
        {
            model.Puroks = await GetActivePuroksAsync();
            return View("New", model);
        }

        var household = new Household
        {
            HouseholdCode = code,
            PurokId = model.PurokId,
            AddressLine = model.AddressLine.Trim(),
            HeadName = model.HeadName.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        db.Households.Add(household);
        await db.SaveChangesAsync();

        await audit.LogAsync(
            "CreateHousehold",
            "Household",
            household.Id.ToString(),
            $"Created household {household.HouseholdCode} ({household.HeadName})",
            HttpContext);

        TempData["message"] = $"Household {household.HouseholdCode} added.";
        return Redirect("/staff/households");
    }

    [HttpGet("/staff/households/{id:int}/edit")]
    public async Task<IActionResult> Edit(int id)
    {
        var household = await db.Households
            .FirstOrDefaultAsync(h => h.Id == id && !h.IsArchived);

        if (household == null)
        {
            TempData["message"] = "Household not found.";
            return Redirect("/staff/households");
        }

        var vm = new HouseholdFormViewModel
        {
            Id = household.Id,
            HouseholdCode = household.HouseholdCode,
            PurokId = household.PurokId,
            AddressLine = household.AddressLine,
            HeadName = household.HeadName,
            Puroks = await GetActivePuroksAsync()
        };

        return View(vm);
    }

    [HttpPost("/staff/households/{id:int}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, HouseholdFormViewModel model)
    {
        var household = await db.Households
            .FirstOrDefaultAsync(h => h.Id == id && !h.IsArchived);

        if (household == null)
        {
            TempData["message"] = "Household not found.";
            return Redirect("/staff/households");
        }

        model.Id = id;
        var code = model.HouseholdCode.Trim().ToUpperInvariant();
        if (await db.Households.AnyAsync(h => h.Id != id && h.HouseholdCode.ToUpper() == code))
        {
            ModelState.AddModelError(nameof(model.HouseholdCode), $"Household code {code} is already used.");
        }

        if (!await db.Puroks.AnyAsync(p => p.Id == model.PurokId && !p.IsArchived))
        {
            ModelState.AddModelError(nameof(model.PurokId), "Selected purok is not valid.");
        }

        if (!ModelState.IsValid)
        {
            model.Puroks = await GetActivePuroksAsync();
            return View("Edit", model);
        }

        household.HouseholdCode = code;
        household.PurokId = model.PurokId;
        household.AddressLine = model.AddressLine.Trim();
        household.HeadName = model.HeadName.Trim();

        await db.SaveChangesAsync();

        await audit.LogAsync(
            "UpdateHousehold",
            "Household",
            household.Id.ToString(),
            $"Updated household {household.HouseholdCode}",
            HttpContext);

        TempData["message"] = $"Household {household.HouseholdCode} updated.";
        return Redirect("/staff/households");
    }

    [HttpPost("/staff/households/{id:int}/archive"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive(int id)
    {
        var household = await db.Households
            .FirstOrDefaultAsync(h => h.Id == id && !h.IsArchived);

        if (household == null)
        {
            TempData["message"] = "Household not found.";
            return Redirect("/staff/households");
        }

        household.IsArchived = true;
        household.ArchivedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        await audit.LogAsync(
            "ArchiveHousehold",
            "Household",
            household.Id.ToString(),
            $"Archived household {household.HouseholdCode}",
            HttpContext);

        TempData["message"] = $"Household {household.HouseholdCode} archived.";
        return Redirect("/staff/households");
    }

    private Task<List<Purok>> GetActivePuroksAsync() =>
        db.Puroks.Where(p => !p.IsArchived).OrderBy(p => p.Name).ToListAsync();

    private async Task<string> SuggestNextCodeAsync()
    {
        var codes = await db.Households
            .Where(h => h.HouseholdCode.StartsWith("HH-"))
            .Select(h => h.HouseholdCode)
            .ToListAsync();

        var maxNum = 0;
        foreach (var code in codes)
        {
            if (code.Length > 3 && int.TryParse(code[3..], out var num) && num > maxNum)
            {
                maxNum = num;
            }
        }

        return $"HH-{maxNum + 1:D3}";
    }
}

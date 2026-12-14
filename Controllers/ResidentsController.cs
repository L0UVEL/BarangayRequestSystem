using BarangaySystem.Data;
using BarangaySystem.Models;
using BarangaySystem.Services;
using BarangaySystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarangaySystem.Controllers;

[Authorize(Roles = "Admin,Staff")]
public class ResidentsController(AppDbContext db, AuditService audit) : Controller
{
    private static readonly string[] AllowedSexValues = ["Male", "Female"];
    private static readonly string[] AllowedCivilStatuses = ["Single", "Married", "Widowed", "Separated"];

    [HttpGet("/staff/residents")]
    public async Task<IActionResult> Index(string? search, int? purokId, string? verified)
    {
        var query = db.Residents
            .Include(r => r.Purok)
            .Include(r => r.Household)
            .Where(r => !r.IsArchived)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(r =>
                r.FirstName.Contains(term) ||
                r.LastName.Contains(term) ||
                r.ContactNumber.Contains(term) ||
                (r.Household != null && r.Household.HouseholdCode.Contains(term)));
        }

        if (purokId.HasValue && purokId.Value > 0)
        {
            query = query.Where(r => r.PurokId == purokId.Value);
        }

        if (verified == "verified")
        {
            query = query.Where(r => r.IsVerified);
        }
        else if (verified == "unverified")
        {
            query = query.Where(r => !r.IsVerified);
        }

        var vm = new ResidentIndexViewModel
        {
            Search = search?.Trim(),
            PurokId = purokId,
            VerifiedFilter = verified,
            Puroks = await GetActivePuroksAsync(),
            Residents = await query
                .OrderBy(r => r.LastName)
                .ThenBy(r => r.FirstName)
                .ToListAsync()
        };

        return View(vm);
    }

    [HttpGet("/staff/residents/new")]
    public async Task<IActionResult> New()
    {
        var vm = new ResidentFormViewModel
        {
            IsVerified = true,
            Puroks = await GetActivePuroksAsync(),
            Households = await GetActiveHouseholdsAsync()
        };
        return View(vm);
    }

    [HttpPost("/staff/residents"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ResidentFormViewModel model)
    {
        await ValidateResidentFormAsync(model);
        if (!ModelState.IsValid)
        {
            model.Puroks = await GetActivePuroksAsync();
            model.Households = await GetActiveHouseholdsAsync();
            return View("New", model);
        }

        var now = DateTime.UtcNow;
        var resident = new Resident
        {
            PurokId = model.PurokId,
            HouseholdId = model.HouseholdId,
            FirstName = model.FirstName.Trim(),
            MiddleName = model.MiddleName.Trim(),
            LastName = model.LastName.Trim(),
            Suffix = model.Suffix.Trim(),
            BirthDate = model.BirthDate!.Value,
            Sex = model.Sex,
            CivilStatus = model.CivilStatus,
            ContactNumber = model.ContactNumber.Trim(),
            Occupation = model.Occupation.Trim(),
            IsVoter = model.IsVoter,
            IsPwd = model.IsPwd,
            IsSoloParent = model.IsSoloParent,
            IsVerified = model.IsVerified,
            PrivacyConsentGiven = true,
            PrivacyConsentAt = now,
            CreatedAt = now
        };

        db.Residents.Add(resident);
        await db.SaveChangesAsync();

        await audit.LogAsync(
            "CreateResident",
            "Resident",
            resident.Id.ToString(),
            $"Encoded resident: {resident.FullName}",
            HttpContext);

        TempData["message"] = $"Resident {resident.FullName} added.";
        return Redirect("/staff/residents");
    }

    [HttpGet("/staff/residents/{id:int}/edit")]
    public async Task<IActionResult> Edit(int id)
    {
        var resident = await db.Residents
            .FirstOrDefaultAsync(r => r.Id == id && !r.IsArchived);

        if (resident == null)
        {
            TempData["message"] = "Resident not found.";
            return Redirect("/staff/residents");
        }

        var vm = new ResidentFormViewModel
        {
            Id = resident.Id,
            FirstName = resident.FirstName,
            MiddleName = resident.MiddleName,
            LastName = resident.LastName,
            Suffix = resident.Suffix,
            BirthDate = resident.BirthDate,
            Sex = resident.Sex,
            CivilStatus = resident.CivilStatus,
            PurokId = resident.PurokId,
            HouseholdId = resident.HouseholdId,
            ContactNumber = resident.ContactNumber,
            Occupation = resident.Occupation,
            IsVoter = resident.IsVoter,
            IsPwd = resident.IsPwd,
            IsSoloParent = resident.IsSoloParent,
            IsVerified = resident.IsVerified,
            Puroks = await GetActivePuroksAsync(),
            Households = await GetActiveHouseholdsAsync()
        };

        return View(vm);
    }

    [HttpPost("/staff/residents/{id:int}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, ResidentFormViewModel model)
    {
        var resident = await db.Residents
            .FirstOrDefaultAsync(r => r.Id == id && !r.IsArchived);

        if (resident == null)
        {
            TempData["message"] = "Resident not found.";
            return Redirect("/staff/residents");
        }

        model.Id = id;
        await ValidateResidentFormAsync(model);
        if (!ModelState.IsValid)
        {
            model.Puroks = await GetActivePuroksAsync();
            model.Households = await GetActiveHouseholdsAsync();
            return View("Edit", model);
        }

        resident.FirstName = model.FirstName.Trim();
        resident.MiddleName = model.MiddleName.Trim();
        resident.LastName = model.LastName.Trim();
        resident.Suffix = model.Suffix.Trim();
        resident.BirthDate = model.BirthDate!.Value;
        resident.Sex = model.Sex;
        resident.CivilStatus = model.CivilStatus;
        resident.PurokId = model.PurokId;
        resident.HouseholdId = model.HouseholdId;
        resident.ContactNumber = model.ContactNumber.Trim();
        resident.Occupation = model.Occupation.Trim();
        resident.IsVoter = model.IsVoter;
        resident.IsPwd = model.IsPwd;
        resident.IsSoloParent = model.IsSoloParent;
        resident.IsVerified = model.IsVerified;

        await db.SaveChangesAsync();

        await audit.LogAsync(
            "UpdateResident",
            "Resident",
            resident.Id.ToString(),
            $"Updated resident profile: {resident.FullName}",
            HttpContext);

        TempData["message"] = $"Resident {resident.FullName} updated.";
        return Redirect("/staff/residents");
    }

    [HttpPost("/staff/residents/{id:int}/toggle-verify"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleVerify(int id)
    {
        var resident = await db.Residents
            .FirstOrDefaultAsync(r => r.Id == id && !r.IsArchived);

        if (resident == null)
        {
            TempData["message"] = "Resident not found.";
            return Redirect("/staff/residents");
        }

        resident.IsVerified = !resident.IsVerified;
        await db.SaveChangesAsync();

        var action = resident.IsVerified ? "VerifyResident" : "UnverifyResident";
        await audit.LogAsync(
            action,
            "Resident",
            resident.Id.ToString(),
            $"Set IsVerified={resident.IsVerified} for {resident.FullName}",
            HttpContext);

        TempData["message"] = $"{resident.FullName} is now {(resident.IsVerified ? "verified" : "unverified")}.";
        return Redirect("/staff/residents");
    }

    [HttpPost("/staff/residents/{id:int}/archive"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive(int id)
    {
        var resident = await db.Residents
            .FirstOrDefaultAsync(r => r.Id == id && !r.IsArchived);

        if (resident == null)
        {
            TempData["message"] = "Resident not found.";
            return Redirect("/staff/residents");
        }

        resident.IsArchived = true;
        resident.ArchivedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        await audit.LogAsync(
            "ArchiveResident",
            "Resident",
            resident.Id.ToString(),
            $"Archived resident: {resident.FullName}",
            HttpContext);

        TempData["message"] = $"Resident {resident.FullName} archived.";
        return Redirect("/staff/residents");
    }

    private async Task ValidateResidentFormAsync(ResidentFormViewModel model)
    {
        if (model.BirthDate.HasValue && model.BirthDate.Value > DateOnly.FromDateTime(DateTime.Today))
        {
            ModelState.AddModelError(nameof(model.BirthDate), "Birthdate cannot be in the future.");
        }

        if (!AllowedSexValues.Contains(model.Sex))
        {
            ModelState.AddModelError(nameof(model.Sex), "Please select Male or Female.");
        }

        if (!AllowedCivilStatuses.Contains(model.CivilStatus))
        {
            ModelState.AddModelError(nameof(model.CivilStatus), "Please select a valid civil status.");
        }

        if (!await db.Puroks.AnyAsync(p => p.Id == model.PurokId && !p.IsArchived))
        {
            ModelState.AddModelError(nameof(model.PurokId), "Selected purok is not valid.");
        }

        if (model.HouseholdId.HasValue &&
            !await db.Households.AnyAsync(h => h.Id == model.HouseholdId.Value && !h.IsArchived))
        {
            ModelState.AddModelError(nameof(model.HouseholdId), "Selected household is not valid.");
        }
    }

    private Task<List<Purok>> GetActivePuroksAsync() =>
        db.Puroks.Where(p => !p.IsArchived).OrderBy(p => p.Name).ToListAsync();

    private Task<List<Household>> GetActiveHouseholdsAsync() =>
        db.Households.Include(h => h.Purok).Where(h => !h.IsArchived).OrderBy(h => h.HouseholdCode).ToListAsync();
}

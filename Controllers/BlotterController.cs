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
public class BlotterController(AppDbContext db, AuditService audit) : Controller
{
    private static readonly string[] AllowedStatuses = ["Open", "Under Mediation", "Settled", "Referred"];

    [HttpGet("/staff/blotter")]
    public async Task<IActionResult> Index(string? search, string? status)
    {
        var query = db.BlotterRecords
            .Where(b => !b.IsArchived)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(b =>
                b.CaseNumber.Contains(term) ||
                b.ComplainantName.Contains(term) ||
                b.RespondentName.Contains(term) ||
                b.IncidentLocation.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(b => b.Status == status);
        }

        var vm = new BlotterIndexViewModel
        {
            Search = search?.Trim(),
            StatusFilter = status,
            Records = await query
                .OrderByDescending(b => b.IncidentDate)
                .ToListAsync()
        };

        return View(vm);
    }

    [HttpGet("/staff/blotter/new")]
    public async Task<IActionResult> New()
    {
        var now = DateTime.Now;
        var vm = new BlotterFormViewModel
        {
            CaseNumber = await SuggestNextCaseNumberAsync(),
            IncidentDate = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0),
            Status = "Open",
            Residents = await GetActiveResidentsAsync()
        };
        return View(vm);
    }

    [HttpPost("/staff/blotter"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BlotterFormViewModel model)
    {
        var caseNumber = model.CaseNumber.Trim().ToUpperInvariant();
        await ValidateBlotterFormAsync(model, caseNumber, excludeId: null);
        if (!ModelState.IsValid)
        {
            model.Residents = await GetActiveResidentsAsync();
            return View("New", model);
        }

        var record = new BlotterRecord
        {
            CaseNumber = caseNumber,
            IncidentDate = model.IncidentDate,
            IncidentLocation = model.IncidentLocation.Trim(),
            ComplainantResidentId = model.ComplainantResidentId,
            ComplainantName = model.ComplainantName.Trim(),
            RespondentResidentId = model.RespondentResidentId,
            RespondentName = model.RespondentName.Trim(),
            Narrative = model.Narrative.Trim(),
            Status = model.Status,
            ResolutionNotes = model.ResolutionNotes.Trim(),
            RecordedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier),
            CreatedAt = DateTime.UtcNow
        };

        db.BlotterRecords.Add(record);
        await db.SaveChangesAsync();

        await audit.LogAsync(
            "CreateBlotter",
            "BlotterRecord",
            record.Id.ToString(),
            $"Recorded blotter case {record.CaseNumber} ({record.Status})",
            HttpContext);

        TempData["message"] = $"Blotter case {record.CaseNumber} recorded.";
        return Redirect($"/staff/blotter/{record.Id}");
    }

    [HttpGet("/staff/blotter/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var record = await db.BlotterRecords
            .Include(b => b.ComplainantResident)
            .Include(b => b.RespondentResident)
            .Include(b => b.RecordedByUser)
            .FirstOrDefaultAsync(b => b.Id == id && !b.IsArchived);

        if (record == null)
        {
            TempData["message"] = "Blotter record not found.";
            return Redirect("/staff/blotter");
        }

        return View(record);
    }

    [HttpGet("/staff/blotter/{id:int}/edit")]
    public async Task<IActionResult> Edit(int id)
    {
        var record = await db.BlotterRecords
            .FirstOrDefaultAsync(b => b.Id == id && !b.IsArchived);

        if (record == null)
        {
            TempData["message"] = "Blotter record not found.";
            return Redirect("/staff/blotter");
        }

        var vm = new BlotterFormViewModel
        {
            Id = record.Id,
            CaseNumber = record.CaseNumber,
            IncidentDate = record.IncidentDate,
            IncidentLocation = record.IncidentLocation,
            ComplainantResidentId = record.ComplainantResidentId,
            ComplainantName = record.ComplainantName,
            RespondentResidentId = record.RespondentResidentId,
            RespondentName = record.RespondentName,
            Narrative = record.Narrative,
            Status = record.Status,
            ResolutionNotes = record.ResolutionNotes,
            Residents = await GetActiveResidentsAsync()
        };

        return View(vm);
    }

    [HttpPost("/staff/blotter/{id:int}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, BlotterFormViewModel model)
    {
        var record = await db.BlotterRecords
            .FirstOrDefaultAsync(b => b.Id == id && !b.IsArchived);

        if (record == null)
        {
            TempData["message"] = "Blotter record not found.";
            return Redirect("/staff/blotter");
        }

        model.Id = id;
        var caseNumber = model.CaseNumber.Trim().ToUpperInvariant();
        await ValidateBlotterFormAsync(model, caseNumber, excludeId: id);
        if (!ModelState.IsValid)
        {
            model.Residents = await GetActiveResidentsAsync();
            return View("Edit", model);
        }

        record.CaseNumber = caseNumber;
        record.IncidentDate = model.IncidentDate;
        record.IncidentLocation = model.IncidentLocation.Trim();
        record.ComplainantResidentId = model.ComplainantResidentId;
        record.ComplainantName = model.ComplainantName.Trim();
        record.RespondentResidentId = model.RespondentResidentId;
        record.RespondentName = model.RespondentName.Trim();
        record.Narrative = model.Narrative.Trim();
        record.Status = model.Status;
        record.ResolutionNotes = model.ResolutionNotes.Trim();

        await db.SaveChangesAsync();

        await audit.LogAsync(
            "UpdateBlotter",
            "BlotterRecord",
            record.Id.ToString(),
            $"Updated blotter case {record.CaseNumber} (status: {record.Status})",
            HttpContext);

        TempData["message"] = $"Blotter case {record.CaseNumber} updated.";
        return Redirect($"/staff/blotter/{record.Id}");
    }

    [HttpPost("/staff/blotter/{id:int}/archive"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive(int id)
    {
        var record = await db.BlotterRecords
            .FirstOrDefaultAsync(b => b.Id == id && !b.IsArchived);

        if (record == null)
        {
            TempData["message"] = "Blotter record not found.";
            return Redirect("/staff/blotter");
        }

        record.IsArchived = true;
        record.ArchivedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        await audit.LogAsync(
            "ArchiveBlotter",
            "BlotterRecord",
            record.Id.ToString(),
            $"Archived blotter case {record.CaseNumber}",
            HttpContext);

        TempData["message"] = $"Blotter case {record.CaseNumber} archived.";
        return Redirect("/staff/blotter");
    }

    private async Task ValidateBlotterFormAsync(BlotterFormViewModel model, string caseNumber, int? excludeId)
    {
        if (!AllowedStatuses.Contains(model.Status))
        {
            ModelState.AddModelError(nameof(model.Status), "Please select a valid case status.");
        }

        var duplicate = await db.BlotterRecords.AnyAsync(b =>
            b.CaseNumber.ToUpper() == caseNumber && (!excludeId.HasValue || b.Id != excludeId.Value));
        if (duplicate)
        {
            ModelState.AddModelError(nameof(model.CaseNumber), $"Case number {caseNumber} already exists.");
        }

        if (model.ComplainantResidentId.HasValue &&
            !await db.Residents.AnyAsync(r => r.Id == model.ComplainantResidentId.Value && !r.IsArchived))
        {
            ModelState.AddModelError(nameof(model.ComplainantResidentId), "Selected complainant resident is not valid.");
        }

        if (model.RespondentResidentId.HasValue &&
            !await db.Residents.AnyAsync(r => r.Id == model.RespondentResidentId.Value && !r.IsArchived))
        {
            ModelState.AddModelError(nameof(model.RespondentResidentId), "Selected respondent resident is not valid.");
        }
    }

    private Task<List<Resident>> GetActiveResidentsAsync() =>
        db.Residents.Where(r => !r.IsArchived).OrderBy(r => r.LastName).ThenBy(r => r.FirstName).ToListAsync();

    private async Task<string> SuggestNextCaseNumberAsync()
    {
        var year = DateTime.UtcNow.Year;
        var prefix = $"BLT-{year}-";
        var existing = await db.BlotterRecords
            .Where(b => b.CaseNumber.StartsWith(prefix))
            .Select(b => b.CaseNumber)
            .ToListAsync();

        var maxNum = 0;
        foreach (var code in existing)
        {
            if (code.Length > prefix.Length && int.TryParse(code[prefix.Length..], out var num) && num > maxNum)
            {
                maxNum = num;
            }
        }

        return $"{prefix}{maxNum + 1:D4}";
    }
}

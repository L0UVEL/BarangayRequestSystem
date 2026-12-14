using BarangaySystem.Data;
using BarangaySystem.Models;
using BarangaySystem.Services;
using BarangaySystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarangaySystem.Controllers;

[Authorize(Roles = "Admin")]
public class SettingsController(
    AppDbContext db,
    DocumentRequestService docService,
    AuditService audit) : Controller
{
    [HttpGet("/admin/settings")]
    public async Task<IActionResult> Index()
    {
        var settings = await docService.GetSettingsAsync();
        var vm = new BarangaySettingViewModel
        {
            BarangayName = settings.BarangayName,
            Municipality = settings.Municipality,
            Province = settings.Province,
            ContactNumber = settings.ContactNumber,
            Email = settings.Email,
            OfficeHours = settings.OfficeHours,
            ClearanceFee = settings.ClearanceFee,
            ResidencyFee = settings.ResidencyFee,
            IndigencyFee = settings.IndigencyFee,
            DefaultValidityMonths = settings.DefaultValidityMonths
        };
        return View(vm);
    }

    [HttpPost("/admin/settings"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(BarangaySettingViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View("Index", model);
        }

        var settings = await db.BarangaySettings.OrderBy(s => s.Id).FirstOrDefaultAsync();
        if (settings == null)
        {
            settings = new BarangaySetting();
            db.BarangaySettings.Add(settings);
        }

        settings.BarangayName = model.BarangayName.Trim();
        settings.Municipality = model.Municipality.Trim();
        settings.Province = model.Province.Trim();
        settings.ContactNumber = model.ContactNumber.Trim();
        settings.Email = model.Email.Trim();
        settings.OfficeHours = model.OfficeHours.Trim();
        settings.ClearanceFee = model.ClearanceFee;
        settings.ResidencyFee = model.ResidencyFee;
        settings.IndigencyFee = model.IndigencyFee;
        settings.DefaultValidityMonths = model.DefaultValidityMonths;
        settings.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();

        await audit.LogAsync(
            "UpdateSettings",
            "BarangaySetting",
            settings.Id.ToString(),
            $"Updated barangay settings ({settings.BarangayName}, Clearance: PHP {settings.ClearanceFee:N2})",
            HttpContext);

        TempData["message"] = "Barangay settings saved.";
        return Redirect("/admin/settings");
    }
}

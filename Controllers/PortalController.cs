using System.Security.Claims;
using BarangaySystem.Data;
using BarangaySystem.Models;
using BarangaySystem.Services;
using BarangaySystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarangaySystem.Controllers;

public class PortalController(
    AppDbContext db,
    UserManager<ApplicationUser> userManager,
    AuditService audit) : Controller
{
    [Authorize(Roles = "Resident")]
    [HttpGet("/portal/resident")]
    public async Task<IActionResult> Resident()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var resident = await db.Residents
            .Include(r => r.Purok)
            .Include(r => r.Household)
            .Include(r => r.DocumentRequests.Where(d => !d.IsArchived))
            .Where(r => r.UserId == userId && !r.IsArchived)
            .FirstOrDefaultAsync();

        if (resident != null)
        {
            resident.DocumentRequests = resident.DocumentRequests
                .OrderByDescending(d => d.RequestedAt)
                .ToList();
        }

        return View(resident);
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpGet("/portal/staff")]
    [HttpGet("/staff/dashboard")]
    public async Task<IActionResult> Staff()
    {
        var activeResidents = await db.Residents
            .Include(r => r.Purok)
            .Where(r => !r.IsArchived)
            .ToListAsync();

        var activePuroks = await db.Puroks
            .Where(p => !p.IsArchived)
            .OrderBy(p => p.Name)
            .ToListAsync();

        var totalResidents = activeResidents.Count;

        static int CalcPercent(int count, int total) =>
            total == 0 ? 0 : (int)Math.Round(count * 100.0 / total);

        var byPurok = activePuroks
            .Select(p =>
            {
                var count = activeResidents.Count(r => r.PurokId == p.Id);
                return new BreakdownItem
                {
                    Label = p.Name,
                    Count = count,
                    Percent = CalcPercent(count, totalResidents)
                };
            })
            .ToList();

        var age0To17 = activeResidents.Count(r => r.Age <= 17);
        var age18To35 = activeResidents.Count(r => r.Age is >= 18 and <= 35);
        var age36To59 = activeResidents.Count(r => r.Age is >= 36 and <= 59);
        var age60Plus = activeResidents.Count(r => r.Age >= 60);

        var byAgeGroup = new List<BreakdownItem>
        {
            new() { Label = "0–17 yrs", Count = age0To17, Percent = CalcPercent(age0To17, totalResidents) },
            new() { Label = "18–35 yrs", Count = age18To35, Percent = CalcPercent(age18To35, totalResidents) },
            new() { Label = "36–59 yrs", Count = age36To59, Percent = CalcPercent(age36To59, totalResidents) },
            new() { Label = "60+ yrs (Senior)", Count = age60Plus, Percent = CalcPercent(age60Plus, totalResidents) }
        };

        var maleCount = activeResidents.Count(r => r.Sex == "Male");
        var femaleCount = activeResidents.Count(r => r.Sex == "Female");

        var bySex = new List<BreakdownItem>
        {
            new() { Label = "Male", Count = maleCount, Percent = CalcPercent(maleCount, totalResidents) },
            new() { Label = "Female", Count = femaleCount, Percent = CalcPercent(femaleCount, totalResidents) }
        };

        var pendingRequestsList = await db.DocumentRequests
            .Include(d => d.Resident)
                .ThenInclude(r => r!.Purok)
            .Where(d => !d.IsArchived && d.Status == "Pending")
            .OrderByDescending(d => d.RequestedAt)
            .Take(8)
            .ToListAsync();

        var vm = new DashboardViewModel
        {
            TotalResidents = totalResidents,
            TotalHouseholds = await db.Households.CountAsync(h => !h.IsArchived),
            UnverifiedResidents = activeResidents.Count(r => !r.IsVerified),
            PendingRequests = await db.DocumentRequests.CountAsync(d => !d.IsArchived && d.Status == "Pending"),
            ActiveBlotterCases = await db.BlotterRecords.CountAsync(b => !b.IsArchived && b.Status != "Settled"),
            PopulationByPurok = byPurok,
            PopulationByAgeGroup = byAgeGroup,
            PopulationBySex = bySex,
            PendingRequestsList = pendingRequestsList
        };

        return View(vm);
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("/portal/admin")]
    public async Task<IActionResult> Admin()
    {
        var users = await userManager.Users
            .OrderByDescending(u => u.CreatedAt)
            .ToListAsync();

        var rows = new List<AdminUserRowViewModel>(users.Count);
        foreach (var user in users)
        {
            var roles = await userManager.GetRolesAsync(user);
            rows.Add(new AdminUserRowViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? "",
                Role = roles.FirstOrDefault() ?? "None",
                IsActive = user.IsActive,
                CreatedAt = user.CreatedAt
            });
        }

        return View(rows);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("/portal/admin/users/{id}/toggle-active"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleUserActive(string id)
    {
        var currentUserId = userManager.GetUserId(User);
        if (id == currentUserId)
        {
            TempData["message"] = "You cannot deactivate your own active admin account.";
            return Redirect("/portal/admin");
        }

        var target = await userManager.FindByIdAsync(id);
        if (target == null)
        {
            TempData["message"] = "User account not found.";
            return Redirect("/portal/admin");
        }

        target.IsActive = !target.IsActive;
        var updateResult = await userManager.UpdateAsync(target);
        if (!updateResult.Succeeded)
        {
            TempData["message"] = "Could not update user status.";
            return Redirect("/portal/admin");
        }

        var actionLabel = target.IsActive ? "ActivateUser" : "DeactivateUser";
        await audit.LogAsync(
            actionLabel,
            "ApplicationUser",
            target.Id,
            $"Set IsActive={target.IsActive} for {target.Email}",
            HttpContext);

        TempData["message"] = $"{target.FullName} is now {(target.IsActive ? "active" : "deactivated")}.";
        return Redirect("/portal/admin");
    }
}

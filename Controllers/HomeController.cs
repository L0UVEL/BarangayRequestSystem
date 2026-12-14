using System.Diagnostics;
using BarangaySystem.Data;
using BarangaySystem.Models;
using BarangaySystem.Services;
using BarangaySystem.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarangaySystem.Controllers;

public class HomeController(AppDbContext db, DocumentRequestService docService) : Controller
{
    public async Task<IActionResult> Index(string? tracking = null)
    {
        var now = DateTime.UtcNow;
        var settings = await docService.GetSettingsAsync();
        var announcements = await db.Announcements
            .Where(a => !a.IsArchived && (a.ExpiresAt == null || a.ExpiresAt >= now))
            .OrderByDescending(a => a.IsPinned)
            .ThenByDescending(a => a.PublishedAt)
            .Take(5)
            .ToListAsync();

        PublicTrackingResultViewModel? trackingResult = null;
        var trackingNotFound = false;

        if (!string.IsNullOrWhiteSpace(tracking))
        {
            var queryCode = tracking.Trim().ToUpperInvariant();
            trackingResult = await db.DocumentRequests
                .Where(d => !d.IsArchived && d.TrackingNumber.ToUpper() == queryCode)
                .Select(d => new PublicTrackingResultViewModel
                {
                    TrackingNumber = d.TrackingNumber,
                    DocumentType = d.DocumentType,
                    Status = d.Status,
                    FeeAmount = d.FeeAmount,
                    Remarks = d.Remarks,
                    RequestedAt = d.RequestedAt,
                    ApprovedAt = d.ApprovedAt,
                    ReleasedAt = d.ReleasedAt
                })
                .FirstOrDefaultAsync();

            trackingNotFound = trackingResult == null;
        }

        var vm = new HomeServiceDeskViewModel
        {
            Settings = settings,
            TrackingQuery = tracking?.Trim(),
            TrackingResult = trackingResult,
            TrackingNotFound = trackingNotFound,
            Announcements = announcements
        };

        return View(vm);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}

using System.Security.Claims;
using BarangaySystem.Data;
using BarangaySystem.Models;
using BarangaySystem.Services;
using BarangaySystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarangaySystem.Controllers;

public class DocumentRequestsController(
    AppDbContext db,
    DocumentRequestService docService,
    AuditService audit) : Controller
{
    private static readonly string[] AllowedDocumentTypes =
    [
        "Barangay Clearance",
        "Certificate of Residency",
        "Certificate of Indigency"
    ];

    // RESIDENT: Show new document request form
    [Authorize(Roles = "Resident")]
    [HttpGet("/requests/new")]
    public async Task<IActionResult> New()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var resident = await db.Residents
            .FirstOrDefaultAsync(r => r.UserId == userId && !r.IsArchived);

        if (resident == null)
        {
            TempData["message"] = "Resident profile not found. Please contact the Barangay Hall.";
            return Redirect("/portal/resident");
        }

        var settings = await docService.GetSettingsAsync();
        var vm = new CreateDocumentRequestViewModel
        {
            ClearanceFee = settings.ClearanceFee,
            ResidencyFee = settings.ResidencyFee,
            IndigencyFee = settings.IndigencyFee,
            IsResidentVerified = resident.IsVerified
        };

        return View(vm);
    }

    // RESIDENT: Submit a new document request
    [Authorize(Roles = "Resident")]
    [HttpPost("/requests"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateDocumentRequestViewModel model)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var resident = await db.Residents
            .FirstOrDefaultAsync(r => r.UserId == userId && !r.IsArchived);

        if (resident == null)
        {
            TempData["message"] = "Resident profile not found. Please contact the Barangay Hall.";
            return Redirect("/portal/resident");
        }

        if (!AllowedDocumentTypes.Contains(model.DocumentType))
        {
            ModelState.AddModelError(nameof(model.DocumentType), "Please select a valid document type.");
        }

        var settings = await docService.GetSettingsAsync();
        if (!ModelState.IsValid)
        {
            model.ClearanceFee = settings.ClearanceFee;
            model.ResidencyFee = settings.ResidencyFee;
            model.IndigencyFee = settings.IndigencyFee;
            model.IsResidentVerified = resident.IsVerified;
            return View("New", model);
        }

        var trackingNumber = await docService.GenerateTrackingNumberAsync();
        var fee = docService.GetDefaultFee(model.DocumentType, settings);

        var request = new DocumentRequest
        {
            TrackingNumber = trackingNumber,
            ResidentId = resident.Id,
            DocumentType = model.DocumentType,
            Purpose = model.Purpose.Trim(),
            Status = "Pending",
            FeeAmount = fee,
            Remarks = "Waiting for staff review.",
            RequestedAt = DateTime.UtcNow
        };

        db.DocumentRequests.Add(request);
        await db.SaveChangesAsync();

        await audit.LogAsync(
            "CreateRequest",
            "DocumentRequest",
            request.Id.ToString(),
            $"Submitted {request.DocumentType} ({request.TrackingNumber})",
            HttpContext);

        TempData["message"] = $"Request {request.TrackingNumber} submitted. Track your status below.";
        return Redirect("/portal/resident");
    }

    // STAFF / ADMIN: Searchable queue of all document requests
    [Authorize(Roles = "Admin,Staff")]
    [HttpGet("/staff/requests")]
    public async Task<IActionResult> Index(string? search, string? status, string? type)
    {
        var query = db.DocumentRequests
            .Include(d => d.Resident)
                .ThenInclude(r => r!.Purok)
            .Where(d => !d.IsArchived)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(d =>
                d.TrackingNumber.Contains(term) ||
                d.Purpose.Contains(term) ||
                (d.Resident != null && (d.Resident.FirstName.Contains(term) || d.Resident.LastName.Contains(term))));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(d => d.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(type))
        {
            query = query.Where(d => d.DocumentType == type);
        }

        var requests = await query
            .OrderBy(d => d.Status == "Pending" ? 0 : d.Status == "Approved" ? 1 : 2)
            .ThenByDescending(d => d.RequestedAt)
            .ToListAsync();

        var vm = new StaffRequestIndexViewModel
        {
            Search = search?.Trim(),
            StatusFilter = status,
            TypeFilter = type,
            Requests = requests
        };

        return View(vm);
    }

    // STAFF / ADMIN: Review one request
    [Authorize(Roles = "Admin,Staff")]
    [HttpGet("/staff/requests/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var request = await db.DocumentRequests
            .Include(d => d.Resident)
                .ThenInclude(r => r!.Purok)
            .Include(d => d.Resident)
                .ThenInclude(r => r!.Household)
            .Include(d => d.ProcessedByUser)
            .FirstOrDefaultAsync(d => d.Id == id && !d.IsArchived);

        if (request == null)
        {
            TempData["message"] = "Document request not found.";
            return Redirect("/staff/requests");
        }

        return View(request);
    }

    // STAFF / ADMIN: Approve a pending request
    [Authorize(Roles = "Admin,Staff")]
    [HttpPost("/staff/requests/{id:int}/approve"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id, string? remarks)
    {
        var request = await db.DocumentRequests
            .FirstOrDefaultAsync(d => d.Id == id && !d.IsArchived);

        if (request == null)
        {
            TempData["message"] = "Document request not found.";
            return Redirect("/staff/requests");
        }

        if (request.Status != "Pending")
        {
            TempData["error"] = "Only pending requests can be approved.";
            return Redirect($"/staff/requests/{id}");
        }

        var settings = await docService.GetSettingsAsync();
        var (sigName, sigTitle) = await docService.GetActiveSignatoryAsync();

        request.Status = "Approved";
        request.ApprovedAt = DateTime.UtcNow;
        request.ValidUntil = DateOnly.FromDateTime(DateTime.Today.AddMonths(settings.DefaultValidityMonths));
        request.SignatoryName = sigName;
        request.SignatoryTitle = sigTitle;
        request.ProcessedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        request.Remarks = string.IsNullOrWhiteSpace(remarks)
            ? "Ready for pickup at the Barangay Hall. Bring a valid ID."
            : remarks.Trim();

        await db.SaveChangesAsync();

        await audit.LogAsync(
            "ApproveRequest",
            "DocumentRequest",
            request.Id.ToString(),
            $"Approved {request.TrackingNumber} ({request.DocumentType})",
            HttpContext);

        TempData["message"] = $"Request {request.TrackingNumber} approved and ready for printing.";
        return Redirect($"/staff/requests/{id}");
    }

    // STAFF / ADMIN: Reject a pending request with a required reason
    [Authorize(Roles = "Admin,Staff")]
    [HttpPost("/staff/requests/{id:int}/reject"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? rejectionReason)
    {
        var request = await db.DocumentRequests
            .FirstOrDefaultAsync(d => d.Id == id && !d.IsArchived);

        if (request == null)
        {
            TempData["message"] = "Document request not found.";
            return Redirect("/staff/requests");
        }

        if (request.Status != "Pending")
        {
            TempData["error"] = "Only pending requests can be rejected.";
            return Redirect($"/staff/requests/{id}");
        }

        if (string.IsNullOrWhiteSpace(rejectionReason))
        {
            TempData["error"] = "Please provide a reason for rejecting this request.";
            return Redirect($"/staff/requests/{id}");
        }

        request.Status = "Rejected";
        request.RejectionReason = rejectionReason.Trim();
        request.Remarks = "Request rejected by barangay staff.";
        request.ProcessedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        await db.SaveChangesAsync();

        await audit.LogAsync(
            "RejectRequest",
            "DocumentRequest",
            request.Id.ToString(),
            $"Rejected {request.TrackingNumber}",
            HttpContext);

        TempData["message"] = $"Request {request.TrackingNumber} marked as rejected.";
        return Redirect($"/staff/requests/{id}");
    }

    // STAFF / ADMIN: Mark an approved request as released (with OR number if paid)
    [Authorize(Roles = "Admin,Staff")]
    [HttpPost("/staff/requests/{id:int}/release"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Release(int id, string? orNumber, string? remarks)
    {
        var request = await db.DocumentRequests
            .FirstOrDefaultAsync(d => d.Id == id && !d.IsArchived);

        if (request == null)
        {
            TempData["message"] = "Document request not found.";
            return Redirect("/staff/requests");
        }

        if (request.Status != "Approved")
        {
            TempData["error"] = "Only approved requests can be marked as released.";
            return Redirect($"/staff/requests/{id}");
        }

        if (request.FeeAmount > 0 && string.IsNullOrWhiteSpace(orNumber))
        {
            TempData["error"] = $"Please enter the Official Receipt (OR) number for the PHP {request.FeeAmount:N2} fee.";
            return Redirect($"/staff/requests/{id}");
        }

        request.Status = "Released";
        request.ReleasedAt = DateTime.UtcNow;
        request.OrNumber = string.IsNullOrWhiteSpace(orNumber) ? "EXEMPT" : orNumber.Trim();
        request.ProcessedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrWhiteSpace(remarks))
        {
            request.Remarks = remarks.Trim();
        }
        else
        {
            request.Remarks = $"Released on {DateTime.Now:MMM dd, yyyy}.";
        }

        await db.SaveChangesAsync();

        await audit.LogAsync(
            "ReleaseRequest",
            "DocumentRequest",
            request.Id.ToString(),
            $"Released {request.TrackingNumber} (OR: {request.OrNumber})",
            HttpContext);

        TempData["message"] = $"Request {request.TrackingNumber} marked as released.";
        return Redirect($"/staff/requests/{id}");
    }

    // STAFF / ADMIN: Archive instead of delete
    [Authorize(Roles = "Admin,Staff")]
    [HttpPost("/staff/requests/{id:int}/archive"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive(int id)
    {
        var request = await db.DocumentRequests
            .FirstOrDefaultAsync(d => d.Id == id && !d.IsArchived);

        if (request == null)
        {
            TempData["message"] = "Document request not found.";
            return Redirect("/staff/requests");
        }

        request.IsArchived = true;
        request.ArchivedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        await audit.LogAsync(
            "ArchiveRequest",
            "DocumentRequest",
            request.Id.ToString(),
            $"Archived {request.TrackingNumber}",
            HttpContext);

        TempData["message"] = $"Request {request.TrackingNumber} archived.";
        return Redirect("/staff/requests");
    }

    // STAFF / ADMIN: Printable official certificate view
    [Authorize(Roles = "Admin,Staff")]
    [HttpGet("/staff/requests/{id:int}/print")]
    public async Task<IActionResult> Print(int id)
    {
        var request = await db.DocumentRequests
            .Include(d => d.Resident)
                .ThenInclude(r => r!.Purok)
            .Include(d => d.Resident)
                .ThenInclude(r => r!.Household)
            .FirstOrDefaultAsync(d => d.Id == id && !d.IsArchived);

        if (request == null)
        {
            TempData["message"] = "Document request not found.";
            return Redirect("/staff/requests");
        }

        if (request.Status is not ("Approved" or "Released"))
        {
            TempData["error"] = "Only approved or released requests can be printed.";
            return Redirect($"/staff/requests/{id}");
        }

        var settings = await docService.GetSettingsAsync();
        var (fallbackName, fallbackTitle) = await docService.GetActiveSignatoryAsync();
        var secretaryName = await docService.GetActiveSecretaryNameAsync();

        await audit.LogAsync(
            "PrintCertificate",
            "DocumentRequest",
            request.Id.ToString(),
            $"Opened printable certificate for {request.TrackingNumber} ({request.DocumentType})",
            HttpContext);

        var vm = new PrintableCertificateViewModel
        {
            Request = request,
            Settings = settings,
            SignatoryName = string.IsNullOrWhiteSpace(request.SignatoryName) ? fallbackName : request.SignatoryName,
            SignatoryTitle = string.IsNullOrWhiteSpace(request.SignatoryTitle) ? fallbackTitle : request.SignatoryTitle,
            SecretaryName = secretaryName
        };

        return View(vm);
    }
}

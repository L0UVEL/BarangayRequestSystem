using System.ComponentModel.DataAnnotations;
using BarangaySystem.Models;

namespace BarangaySystem.ViewModels;

public class HomeServiceDeskViewModel
{
    public BarangaySetting Settings { get; set; } = new();
    public string? TrackingQuery { get; set; }
    public PublicTrackingResultViewModel? TrackingResult { get; set; }
    public bool TrackingNotFound { get; set; }
    public List<Announcement> Announcements { get; set; } = [];
}

public class PublicTrackingResultViewModel
{
    public string TrackingNumber { get; set; } = "";
    public string DocumentType { get; set; } = "";
    public string Status { get; set; } = "";
    public decimal FeeAmount { get; set; }
    public string Remarks { get; set; } = "";
    public DateTime RequestedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime? ReleasedAt { get; set; }
}

public class CreateDocumentRequestViewModel
{
    [Required(ErrorMessage = "Please select a document type.")]
    public string DocumentType { get; set; } = "";

    [Required(ErrorMessage = "Please state the purpose of your request.")]
    [MaxLength(200, ErrorMessage = "Purpose cannot exceed 200 characters.")]
    public string Purpose { get; set; } = "";

    public decimal ClearanceFee { get; set; }
    public decimal ResidencyFee { get; set; }
    public decimal IndigencyFee { get; set; }
    public bool IsResidentVerified { get; set; }
}

public class StaffRequestIndexViewModel
{
    public string? Search { get; set; }
    public string? StatusFilter { get; set; }
    public string? TypeFilter { get; set; }
    public List<DocumentRequest> Requests { get; set; } = [];
}

public class PrintableCertificateViewModel
{
    public DocumentRequest Request { get; set; } = new();
    public BarangaySetting Settings { get; set; } = new();
    public string SignatoryName { get; set; } = "";
    public string SignatoryTitle { get; set; } = "";
    public string SecretaryName { get; set; } = "";
}

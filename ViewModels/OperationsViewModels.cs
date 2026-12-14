using System.ComponentModel.DataAnnotations;
using BarangaySystem.Models;

namespace BarangaySystem.ViewModels;

public class BlotterIndexViewModel
{
    public string? Search { get; set; }
    public string? StatusFilter { get; set; }
    public List<BlotterRecord> Records { get; set; } = [];
}

public class BlotterFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Case number is required.")]
    [MaxLength(30)]
    public string CaseNumber { get; set; } = "";

    [Required(ErrorMessage = "Incident date and time are required.")]
    public DateTime IncidentDate { get; set; } = DateTime.Now;

    [Required(ErrorMessage = "Incident location is required.")]
    [MaxLength(200)]
    public string IncidentLocation { get; set; } = "";

    public int? ComplainantResidentId { get; set; }

    [Required(ErrorMessage = "Complainant name is required.")]
    [MaxLength(120)]
    public string ComplainantName { get; set; } = "";

    public int? RespondentResidentId { get; set; }

    [Required(ErrorMessage = "Respondent name is required.")]
    [MaxLength(120)]
    public string RespondentName { get; set; } = "";

    [Required(ErrorMessage = "Incident narrative is required.")]
    public string Narrative { get; set; } = "";

    [Required(ErrorMessage = "Case status is required.")]
    [MaxLength(30)]
    public string Status { get; set; } = "Open";

    public string ResolutionNotes { get; set; } = "";

    public List<Resident> Residents { get; set; } = [];
}

public class BreakdownItem
{
    public string Label { get; set; } = "";
    public int Count { get; set; }
    public int Percent { get; set; }
}

public class DashboardViewModel
{
    public int TotalResidents { get; set; }
    public int TotalHouseholds { get; set; }
    public int UnverifiedResidents { get; set; }
    public int PendingRequests { get; set; }
    public int ActiveBlotterCases { get; set; }
    public List<BreakdownItem> PopulationByPurok { get; set; } = [];
    public List<BreakdownItem> PopulationByAgeGroup { get; set; } = [];
    public List<BreakdownItem> PopulationBySex { get; set; } = [];
    public List<DocumentRequest> PendingRequestsList { get; set; } = [];
}

public class AuditLogIndexViewModel
{
    public string? Search { get; set; }
    public string? ActionFilter { get; set; }
    public List<string> AvailableActions { get; set; } = [];
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalCount { get; set; }
    public List<AuditLog> Logs { get; set; } = [];
}

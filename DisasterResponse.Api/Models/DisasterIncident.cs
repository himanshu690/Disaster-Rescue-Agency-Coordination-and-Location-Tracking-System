namespace DisasterResponse.Api.Models;

public class DisasterIncident
{
    public int Id { get; set; }
    public string? ExternalEventId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string DisasterType { get; set; } = string.Empty;
    public IncidentSeverity Severity { get; set; } = IncidentSeverity.High;
    public IncidentStatus Status { get; set; } = IncidentStatus.Reported;
    public string Description { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }

    public int ReportedByUserId { get; set; }
    public string ReportedByName { get; set; } = string.Empty;
    public DateTime ReportedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }

    public ICollection<IncidentCoordination> Coordinations { get; set; } = new List<IncidentCoordination>();
}

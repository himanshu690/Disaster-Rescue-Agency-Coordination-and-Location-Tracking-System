using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace DisasterResponse.Api.Models;

public class DisasterIncident
{
    [BsonId]
    public int Id { get; set; }
    public string? ExternalEventId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string DisasterType { get; set; } = string.Empty;

    [BsonRepresentation(BsonType.String)]
    public IncidentSeverity Severity { get; set; } = IncidentSeverity.High;

    [BsonRepresentation(BsonType.String)]
    public IncidentStatus Status { get; set; } = IncidentStatus.Reported;
    public string Description { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }

    public int ReportedByUserId { get; set; }
    public string ReportedByName { get; set; } = string.Empty;
    public DateTime ReportedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }

    [BsonIgnore]
    public ICollection<IncidentCoordination> Coordinations { get; set; } = new List<IncidentCoordination>();
}

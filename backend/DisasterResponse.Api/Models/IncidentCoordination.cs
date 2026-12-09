using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace DisasterResponse.Api.Models;

public class IncidentCoordination
{
    [BsonId]
    public int Id { get; set; }
    public int IncidentId { get; set; }

    [BsonIgnore]
    public DisasterIncident? Incident { get; set; }

    public int AgencyId { get; set; }

    [BsonIgnore]
    public RescueAgency? Agency { get; set; }

    public int CoordinatedByUserId { get; set; }
    public string CoordinatedByName { get; set; } = string.Empty;

    [BsonRepresentation(BsonType.String)]
    public CoordinationStatus Status { get; set; } = CoordinationStatus.Requested;
    public string Notes { get; set; } = string.Empty;
    public double DistanceKm { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

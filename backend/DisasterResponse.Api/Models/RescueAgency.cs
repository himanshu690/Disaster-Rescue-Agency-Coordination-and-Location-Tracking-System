using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace DisasterResponse.Api.Models;

public class RescueAgency
{
    [BsonId]
    public int Id { get; set; }
    public int UserId { get; set; }

    [BsonIgnore]
    public User? User { get; set; }

    public string OrganizationName { get; set; } = string.Empty;
    public string RegistrationNumber { get; set; } = string.Empty;
    public string ContactPerson { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;

    public double Latitude { get; set; }
    public double Longitude { get; set; }

    public string ServicesCsv { get; set; } = string.Empty;
    public string DisasterTypesCsv { get; set; } = string.Empty;
    public string ResourcesSummary { get; set; } = string.Empty;
    public int TeamSize { get; set; }

    [BsonRepresentation(BsonType.String)]
    public VerificationStatus VerificationStatus { get; set; } = VerificationStatus.Pending;

    [BsonRepresentation(BsonType.String)]
    public AvailabilityStatus AvailabilityStatus { get; set; } = AvailabilityStatus.Available;

    public DateTime? VerifiedAt { get; set; }
    public int? VerifiedByUserId { get; set; }
    public DateTime LastStatusUpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [BsonIgnore]
    public ICollection<IncidentCoordination> Coordinations { get; set; } = new List<IncidentCoordination>();
}

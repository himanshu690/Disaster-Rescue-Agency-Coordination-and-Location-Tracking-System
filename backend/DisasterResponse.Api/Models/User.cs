using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace DisasterResponse.Api.Models;

public class User
{
    [BsonId]
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;

    [BsonRepresentation(BsonType.String)]
    public UserRole Role { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [BsonIgnore]
    public RescueAgency? RescueAgency { get; set; }
}

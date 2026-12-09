using DisasterResponse.Api.Models;

namespace DisasterResponse.Api.DTOs;

public record LoginRequest(string Email, string Password);

public record RegisterAuthorityRequest(
    string FullName,
    string Email,
    string Password
);

public record RegisterAgencyRequest(
    string FullName,
    string Email,
    string Password,
    string OrganizationName,
    string RegistrationNumber,
    string ContactPerson,
    string Phone,
    string Address,
    double Latitude,
    double Longitude,
    string ServicesCsv,
    string DisasterTypesCsv,
    string ResourcesSummary,
    int TeamSize
);

public record AuthResponse(
    string Token,
    int UserId,
    string FullName,
    string Email,
    string Role,
    int? AgencyId
);

public record UserDto(
    int Id,
    string FullName,
    string Email,
    string Role,
    bool IsActive,
    DateTime CreatedAt
);

public record AgencyDto(
    int Id,
    int UserId,
    string OrganizationName,
    string RegistrationNumber,
    string ContactPerson,
    string Phone,
    string Email,
    string Address,
    double Latitude,
    double Longitude,
    string[] Services,
    string[] DisasterTypes,
    string ResourcesSummary,
    int TeamSize,
    string VerificationStatus,
    string AvailabilityStatus,
    DateTime? VerifiedAt,
    DateTime LastStatusUpdatedAt,
    double? DistanceKm
);

public record UpdateAgencyProfileRequest(
    string OrganizationName,
    string ContactPerson,
    string Phone,
    string Address,
    double Latitude,
    double Longitude,
    string ServicesCsv,
    string DisasterTypesCsv,
    string ResourcesSummary,
    int TeamSize
);

public record UpdateAvailabilityRequest(AvailabilityStatus AvailabilityStatus);

public record VerifyAgencyRequest(VerificationStatus VerificationStatus);

public record IncidentDto(
    int Id,
    string Title,
    string DisasterType,
    string Severity,
    string Status,
    string Description,
    string Address,
    double Latitude,
    double Longitude,
    int ReportedByUserId,
    string ReportedByName,
    DateTime ReportedAt,
    DateTime? ResolvedAt,
    IReadOnlyList<CoordinationDto> Coordinations
);

public record CreateIncidentRequest(
    string Title,
    string DisasterType,
    IncidentSeverity Severity,
    string Description,
    string Address,
    double Latitude,
    double Longitude
);

public record UpdateIncidentStatusRequest(IncidentStatus Status);

public record CoordinationDto(
    int Id,
    int IncidentId,
    string IncidentTitle,
    int AgencyId,
    string AgencyName,
    string AgencyPhone,
    string AgencyAvailability,
    string CoordinatedByName,
    string Status,
    string Notes,
    double DistanceKm,
    DateTime CreatedAt,
    DateTime UpdatedAt
);

public record CreateCoordinationRequest(
    int IncidentId,
    int AgencyId,
    string Notes
);

public record UpdateCoordinationStatusRequest(
    CoordinationStatus Status,
    string? Notes
);

public record DashboardStatsDto(
    int TotalAgencies,
    int VerifiedAgencies,
    int PendingVerifications,
    int AvailableAgencies,
    int BusyAgencies,
    int ActiveIncidents,
    int TotalIncidents,
    int ActiveCoordinations
);

public record LiveSyncResultDto(
    int AddedCount,
    int EonetAdded,
    int UsgsAdded,
    int TotalFetched
);

namespace DisasterResponse.Api.Models;

public enum UserRole
{
    Administrator,
    RescueAgency,
    AuthorizedAuthority
}

public enum VerificationStatus
{
    Pending,
    Verified,
    Rejected
}

public enum AvailabilityStatus
{
    Available,
    BusyOnMission,
    TemporarilyUnavailable
}

public enum IncidentSeverity
{
    Low,
    Medium,
    High,
    Critical
}

public enum IncidentStatus
{
    Reported,
    Coordinating,
    InProgress,
    Resolved
}

public enum CoordinationStatus
{
    Requested,
    Dispatched,
    OnSite,
    Completed,
    Cancelled
}

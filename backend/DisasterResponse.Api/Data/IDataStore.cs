using DisasterResponse.Api.Models;

namespace DisasterResponse.Api.Data;

public interface IDataStore
{
    Task EnsureInitializedAsync();

    // Users
    Task<bool> AnyUsersAsync();
    Task<User?> GetUserByIdAsync(int id);
    Task<User?> GetUserByEmailAsync(string email, bool includeAgency = false);
    Task<List<User>> GetUsersOrderedByCreatedAtDescAsync();
    Task<User> CreateUserAsync(User user);
    Task UpdateUserAsync(User user);

    // Rescue Agencies
    Task<List<RescueAgency>> GetAgenciesAsync(VerificationStatus? verificationStatus, AvailabilityStatus? availabilityStatus);
    Task<RescueAgency?> GetAgencyByIdAsync(int id);
    Task<RescueAgency?> GetAgencyByUserIdAsync(int userId);
    Task<RescueAgency> CreateAgencyAsync(RescueAgency agency);
    Task UpdateAgencyAsync(RescueAgency agency);
    Task<long> CountAgenciesAsync(VerificationStatus? verificationStatus = null, AvailabilityStatus? availabilityStatus = null);

    // Disaster Incidents
    Task<List<DisasterIncident>> GetIncidentsAsync(IncidentStatus? status = null, bool includeCoordinations = true);
    Task<DisasterIncident?> GetIncidentByIdAsync(int id, bool includeCoordinations = true);
    Task<HashSet<string>> GetExistingExternalEventIdsAsync(CancellationToken ct = default);
    Task<DisasterIncident> CreateIncidentAsync(DisasterIncident incident);
    Task CreateIncidentsRangeAsync(IEnumerable<DisasterIncident> incidents, CancellationToken ct = default);
    Task UpdateIncidentAsync(DisasterIncident incident);
    Task<(long Total, long Active)> GetIncidentCountsAsync();

    // Incident Coordinations
    Task<List<IncidentCoordination>> GetCoordinationsAsync(int? incidentId = null, int? agencyId = null);
    Task<IncidentCoordination?> GetCoordinationByIdAsync(int id);
    Task<IncidentCoordination> CreateCoordinationAsync(IncidentCoordination coordination);
    Task UpdateCoordinationAsync(IncidentCoordination coordination);
    Task<long> CountActiveCoordinationsAsync();
}

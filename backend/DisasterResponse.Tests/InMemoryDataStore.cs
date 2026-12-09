using DisasterResponse.Api.Data;
using DisasterResponse.Api.Models;

namespace DisasterResponse.Tests;

public class InMemoryDataStore : IDataStore
{
    private readonly object _lock = new();
    private int _userSeq;
    private int _agencySeq;
    private int _incidentSeq;
    private int _coordinationSeq;

    private readonly List<User> _users = new();
    private readonly List<RescueAgency> _agencies = new();
    private readonly List<DisasterIncident> _incidents = new();
    private readonly List<IncidentCoordination> _coordinations = new();

    public Task EnsureInitializedAsync() => Task.CompletedTask;

    public Task<bool> AnyUsersAsync()
    {
        lock (_lock) return Task.FromResult(_users.Count > 0);
    }

    public Task<User?> GetUserByIdAsync(int id)
    {
        lock (_lock) return Task.FromResult(_users.FirstOrDefault(u => u.Id == id));
    }

    public Task<User?> GetUserByEmailAsync(string email, bool includeAgency = false)
    {
        var normalized = email.Trim().ToLowerInvariant();
        lock (_lock)
        {
            var user = _users.FirstOrDefault(u => u.Email.Equals(normalized, StringComparison.OrdinalIgnoreCase));
            if (user is not null && includeAgency)
            {
                user.RescueAgency = _agencies.FirstOrDefault(a => a.UserId == user.Id);
            }
            return Task.FromResult(user);
        }
    }

    public Task<List<User>> GetUsersOrderedByCreatedAtDescAsync()
    {
        lock (_lock) return Task.FromResult(_users.OrderByDescending(u => u.CreatedAt).ToList());
    }

    public Task<User> CreateUserAsync(User user)
    {
        lock (_lock)
        {
            user.Id = ++_userSeq;
            _users.Add(user);
            return Task.FromResult(user);
        }
    }

    public Task UpdateUserAsync(User user)
    {
        lock (_lock)
        {
            var idx = _users.FindIndex(u => u.Id == user.Id);
            if (idx >= 0) _users[idx] = user;
            return Task.CompletedTask;
        }
    }

    public Task<List<RescueAgency>> GetAgenciesAsync(VerificationStatus? verificationStatus, AvailabilityStatus? availabilityStatus)
    {
        lock (_lock)
        {
            var query = _agencies.AsEnumerable();
            if (verificationStatus.HasValue)
                query = query.Where(a => a.VerificationStatus == verificationStatus.Value);
            if (availabilityStatus.HasValue)
                query = query.Where(a => a.AvailabilityStatus == availabilityStatus.Value);
            return Task.FromResult(query.ToList());
        }
    }

    public Task<RescueAgency?> GetAgencyByIdAsync(int id)
    {
        lock (_lock) return Task.FromResult(_agencies.FirstOrDefault(a => a.Id == id));
    }

    public Task<RescueAgency?> GetAgencyByUserIdAsync(int userId)
    {
        lock (_lock) return Task.FromResult(_agencies.FirstOrDefault(a => a.UserId == userId));
    }

    public Task<RescueAgency> CreateAgencyAsync(RescueAgency agency)
    {
        lock (_lock)
        {
            agency.Id = ++_agencySeq;
            _agencies.Add(agency);
            return Task.FromResult(agency);
        }
    }

    public Task UpdateAgencyAsync(RescueAgency agency)
    {
        lock (_lock)
        {
            var idx = _agencies.FindIndex(a => a.Id == agency.Id);
            if (idx >= 0) _agencies[idx] = agency;
            return Task.CompletedTask;
        }
    }

    public Task<long> CountAgenciesAsync(VerificationStatus? verificationStatus = null, AvailabilityStatus? availabilityStatus = null)
    {
        lock (_lock)
        {
            var query = _agencies.AsEnumerable();
            if (verificationStatus.HasValue)
                query = query.Where(a => a.VerificationStatus == verificationStatus.Value);
            if (availabilityStatus.HasValue)
                query = query.Where(a => a.AvailabilityStatus == availabilityStatus.Value);
            return Task.FromResult((long)query.Count());
        }
    }

    public Task<List<DisasterIncident>> GetIncidentsAsync(IncidentStatus? status = null, bool includeCoordinations = true)
    {
        lock (_lock)
        {
            var query = _incidents.AsEnumerable();
            if (status.HasValue)
                query = query.Where(i => i.Status == status.Value);

            var result = query.OrderByDescending(i => i.ReportedAt).ToList();
            if (includeCoordinations)
            {
                foreach (var inc in result)
                {
                    var coords = _coordinations.Where(c => c.IncidentId == inc.Id).ToList();
                    foreach (var c in coords)
                    {
                        c.Agency = _agencies.FirstOrDefault(a => a.Id == c.AgencyId);
                    }
                    inc.Coordinations = coords;
                }
            }
            return Task.FromResult(result);
        }
    }

    public Task<DisasterIncident?> GetIncidentByIdAsync(int id, bool includeCoordinations = true)
    {
        lock (_lock)
        {
            var inc = _incidents.FirstOrDefault(i => i.Id == id);
            if (inc is not null && includeCoordinations)
            {
                var coords = _coordinations.Where(c => c.IncidentId == inc.Id).ToList();
                foreach (var c in coords)
                {
                    c.Agency = _agencies.FirstOrDefault(a => a.Id == c.AgencyId);
                }
                inc.Coordinations = coords;
            }
            return Task.FromResult(inc);
        }
    }

    public Task<HashSet<string>> GetExistingExternalEventIdsAsync(CancellationToken ct = default)
    {
        lock (_lock)
        {
            return Task.FromResult(_incidents
                .Where(i => i.ExternalEventId != null)
                .Select(i => i.ExternalEventId!)
                .ToHashSet(StringComparer.Ordinal));
        }
    }

    public Task<DisasterIncident> CreateIncidentAsync(DisasterIncident incident)
    {
        lock (_lock)
        {
            incident.Id = ++_incidentSeq;
            _incidents.Add(incident);
            return Task.FromResult(incident);
        }
    }

    public Task CreateIncidentsRangeAsync(IEnumerable<DisasterIncident> incidents, CancellationToken ct = default)
    {
        lock (_lock)
        {
            foreach (var incident in incidents)
            {
                incident.Id = ++_incidentSeq;
                _incidents.Add(incident);
            }
            return Task.CompletedTask;
        }
    }

    public Task UpdateIncidentAsync(DisasterIncident incident)
    {
        lock (_lock)
        {
            var idx = _incidents.FindIndex(i => i.Id == incident.Id);
            if (idx >= 0) _incidents[idx] = incident;
            return Task.CompletedTask;
        }
    }

    public Task<(long Total, long Active)> GetIncidentCountsAsync()
    {
        lock (_lock)
        {
            var total = (long)_incidents.Count;
            var active = (long)_incidents.Count(i => i.Status != IncidentStatus.Resolved);
            return Task.FromResult((total, active));
        }
    }

    public Task<List<IncidentCoordination>> GetCoordinationsAsync(int? incidentId = null, int? agencyId = null)
    {
        lock (_lock)
        {
            var query = _coordinations.AsEnumerable();
            if (incidentId.HasValue)
                query = query.Where(c => c.IncidentId == incidentId.Value);
            if (agencyId.HasValue)
                query = query.Where(c => c.AgencyId == agencyId.Value);

            var list = query.OrderByDescending(c => c.CreatedAt).ToList();
            foreach (var c in list)
            {
                c.Incident = _incidents.FirstOrDefault(i => i.Id == c.IncidentId);
                c.Agency = _agencies.FirstOrDefault(a => a.Id == c.AgencyId);
            }
            return Task.FromResult(list);
        }
    }

    public Task<IncidentCoordination?> GetCoordinationByIdAsync(int id)
    {
        lock (_lock)
        {
            var c = _coordinations.FirstOrDefault(x => x.Id == id);
            if (c is not null)
            {
                c.Incident = _incidents.FirstOrDefault(i => i.Id == c.IncidentId);
                c.Agency = _agencies.FirstOrDefault(a => a.Id == c.AgencyId);
            }
            return Task.FromResult(c);
        }
    }

    public Task<IncidentCoordination> CreateCoordinationAsync(IncidentCoordination coordination)
    {
        lock (_lock)
        {
            coordination.Id = ++_coordinationSeq;
            _coordinations.Add(coordination);
            return Task.FromResult(coordination);
        }
    }

    public Task UpdateCoordinationAsync(IncidentCoordination coordination)
    {
        lock (_lock)
        {
            var idx = _coordinations.FindIndex(c => c.Id == coordination.Id);
            if (idx >= 0) _coordinations[idx] = coordination;
            return Task.CompletedTask;
        }
    }

    public Task<long> CountActiveCoordinationsAsync()
    {
        lock (_lock)
        {
            return Task.FromResult((long)_coordinations.Count(c =>
                c.Status != CoordinationStatus.Completed &&
                c.Status != CoordinationStatus.Cancelled));
        }
    }
}

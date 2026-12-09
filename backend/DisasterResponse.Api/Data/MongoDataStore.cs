using DisasterResponse.Api.Models;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;

namespace DisasterResponse.Api.Data;

public class MongoDataStore : IDataStore
{
    private readonly IMongoCollection<User> _users;
    private readonly IMongoCollection<RescueAgency> _agencies;
    private readonly IMongoCollection<DisasterIncident> _incidents;
    private readonly IMongoCollection<IncidentCoordination> _coordinations;
    private readonly IMongoCollection<SequenceCounter> _counters;

    public MongoDataStore(IMongoDatabase database)
    {
        _users = database.GetCollection<User>("users");
        _agencies = database.GetCollection<RescueAgency>("rescue_agencies");
        _incidents = database.GetCollection<DisasterIncident>("disaster_incidents");
        _coordinations = database.GetCollection<IncidentCoordination>("incident_coordinations");
        _counters = database.GetCollection<SequenceCounter>("counters");
    }

    public async Task EnsureInitializedAsync()
    {
        var emailIndex = new CreateIndexModel<User>(
            Builders<User>.IndexKeys.Ascending(u => u.Email),
            new CreateIndexOptions { Unique = true });

        await _users.Indexes.CreateOneAsync(emailIndex);
    }

    private async Task<int> NextIdAsync(string collectionName, CancellationToken ct = default)
    {
        var filter = Builders<SequenceCounter>.Filter.Eq(c => c.Id, collectionName);
        var update = Builders<SequenceCounter>.Update.Inc(c => c.Seq, 1);
        var options = new FindOneAndUpdateOptions<SequenceCounter>
        {
            IsUpsert = true,
            ReturnDocument = ReturnDocument.After
        };
        var counter = await _counters.FindOneAndUpdateAsync(filter, update, options, ct);
        return counter.Seq;
    }

    // Users
    public async Task<bool> AnyUsersAsync() =>
        await _users.Find(_ => true).Limit(1).AnyAsync();

    public async Task<User?> GetUserByIdAsync(int id) =>
        await _users.Find(u => u.Id == id).FirstOrDefaultAsync();

    public async Task<User?> GetUserByEmailAsync(string email, bool includeAgency = false)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var user = await _users.Find(u => u.Email == normalized).FirstOrDefaultAsync();
        if (user is not null && includeAgency)
        {
            user.RescueAgency = await _agencies.Find(a => a.UserId == user.Id).FirstOrDefaultAsync();
        }
        return user;
    }

    public async Task<List<User>> GetUsersOrderedByCreatedAtDescAsync() =>
        await _users.Find(_ => true).SortByDescending(u => u.CreatedAt).ToListAsync();

    public async Task<User> CreateUserAsync(User user)
    {
        user.Id = await NextIdAsync("users");
        await _users.InsertOneAsync(user);
        return user;
    }

    public async Task UpdateUserAsync(User user) =>
        await _users.ReplaceOneAsync(u => u.Id == user.Id, user);

    // Rescue Agencies
    public async Task<List<RescueAgency>> GetAgenciesAsync(
        VerificationStatus? verificationStatus,
        AvailabilityStatus? availabilityStatus)
    {
        var filter = Builders<RescueAgency>.Filter.Empty;
        if (verificationStatus.HasValue)
            filter &= Builders<RescueAgency>.Filter.Eq(a => a.VerificationStatus, verificationStatus.Value);
        if (availabilityStatus.HasValue)
            filter &= Builders<RescueAgency>.Filter.Eq(a => a.AvailabilityStatus, availabilityStatus.Value);

        return await _agencies.Find(filter).ToListAsync();
    }

    public async Task<RescueAgency?> GetAgencyByIdAsync(int id) =>
        await _agencies.Find(a => a.Id == id).FirstOrDefaultAsync();

    public async Task<RescueAgency?> GetAgencyByUserIdAsync(int userId) =>
        await _agencies.Find(a => a.UserId == userId).FirstOrDefaultAsync();

    public async Task<RescueAgency> CreateAgencyAsync(RescueAgency agency)
    {
        agency.Id = await NextIdAsync("rescue_agencies");
        await _agencies.InsertOneAsync(agency);
        return agency;
    }

    public async Task UpdateAgencyAsync(RescueAgency agency) =>
        await _agencies.ReplaceOneAsync(a => a.Id == agency.Id, agency);

    public async Task<long> CountAgenciesAsync(
        VerificationStatus? verificationStatus = null,
        AvailabilityStatus? availabilityStatus = null)
    {
        var filter = Builders<RescueAgency>.Filter.Empty;
        if (verificationStatus.HasValue)
            filter &= Builders<RescueAgency>.Filter.Eq(a => a.VerificationStatus, verificationStatus.Value);
        if (availabilityStatus.HasValue)
            filter &= Builders<RescueAgency>.Filter.Eq(a => a.AvailabilityStatus, availabilityStatus.Value);

        return await _agencies.CountDocumentsAsync(filter);
    }

    // Disaster Incidents
    public async Task<List<DisasterIncident>> GetIncidentsAsync(
        IncidentStatus? status = null,
        bool includeCoordinations = true)
    {
        var filter = status.HasValue
            ? Builders<DisasterIncident>.Filter.Eq(i => i.Status, status.Value)
            : Builders<DisasterIncident>.Filter.Empty;

        var incidents = await _incidents.Find(filter)
            .SortByDescending(i => i.ReportedAt)
            .ToListAsync();

        if (includeCoordinations && incidents.Count > 0)
        {
            await PopulateIncidentCoordinationsAsync(incidents);
        }

        return incidents;
    }

    public async Task<DisasterIncident?> GetIncidentByIdAsync(int id, bool includeCoordinations = true)
    {
        var incident = await _incidents.Find(i => i.Id == id).FirstOrDefaultAsync();
        if (incident is not null && includeCoordinations)
        {
            await PopulateIncidentCoordinationsAsync([incident]);
        }
        return incident;
    }

    public async Task<HashSet<string>> GetExistingExternalEventIdsAsync(CancellationToken ct = default)
    {
        var filter = Builders<DisasterIncident>.Filter.Ne(i => i.ExternalEventId, null);
        var ids = await _incidents.Find(filter)
            .Project(i => i.ExternalEventId!)
            .ToListAsync(ct);

        return ids.ToHashSet(StringComparer.Ordinal);
    }

    public async Task<DisasterIncident> CreateIncidentAsync(DisasterIncident incident)
    {
        incident.Id = await NextIdAsync("disaster_incidents");
        await _incidents.InsertOneAsync(incident);
        return incident;
    }

    public async Task CreateIncidentsRangeAsync(IEnumerable<DisasterIncident> incidents, CancellationToken ct = default)
    {
        var list = incidents.ToList();
        if (list.Count == 0)
            return;

        foreach (var incident in list)
        {
            incident.Id = await NextIdAsync("disaster_incidents", ct);
        }
        await _incidents.InsertManyAsync(list, cancellationToken: ct);
    }

    public async Task UpdateIncidentAsync(DisasterIncident incident) =>
        await _incidents.ReplaceOneAsync(i => i.Id == incident.Id, incident);

    public async Task<(long Total, long Active)> GetIncidentCountsAsync()
    {
        var total = await _incidents.CountDocumentsAsync(Builders<DisasterIncident>.Filter.Empty);
        var active = await _incidents.CountDocumentsAsync(
            Builders<DisasterIncident>.Filter.Ne(i => i.Status, IncidentStatus.Resolved));
        return (total, active);
    }

    // Incident Coordinations
    public async Task<List<IncidentCoordination>> GetCoordinationsAsync(int? incidentId = null, int? agencyId = null)
    {
        var filter = Builders<IncidentCoordination>.Filter.Empty;
        if (incidentId.HasValue)
            filter &= Builders<IncidentCoordination>.Filter.Eq(c => c.IncidentId, incidentId.Value);
        if (agencyId.HasValue)
            filter &= Builders<IncidentCoordination>.Filter.Eq(c => c.AgencyId, agencyId.Value);

        var list = await _coordinations.Find(filter)
            .SortByDescending(c => c.CreatedAt)
            .ToListAsync();

        await PopulateCoordinationRefsAsync(list);
        return list;
    }

    public async Task<IncidentCoordination?> GetCoordinationByIdAsync(int id)
    {
        var coordination = await _coordinations.Find(c => c.Id == id).FirstOrDefaultAsync();
        if (coordination is not null)
        {
            await PopulateCoordinationRefsAsync([coordination]);
        }
        return coordination;
    }

    public async Task<IncidentCoordination> CreateCoordinationAsync(IncidentCoordination coordination)
    {
        coordination.Id = await NextIdAsync("incident_coordinations");
        await _coordinations.InsertOneAsync(coordination);
        return coordination;
    }

    public async Task UpdateCoordinationAsync(IncidentCoordination coordination) =>
        await _coordinations.ReplaceOneAsync(c => c.Id == coordination.Id, coordination);

    public async Task<long> CountActiveCoordinationsAsync()
    {
        var filter = Builders<IncidentCoordination>.Filter.And(
            Builders<IncidentCoordination>.Filter.Ne(c => c.Status, CoordinationStatus.Completed),
            Builders<IncidentCoordination>.Filter.Ne(c => c.Status, CoordinationStatus.Cancelled));
        return await _coordinations.CountDocumentsAsync(filter);
    }

    private async Task PopulateIncidentCoordinationsAsync(List<DisasterIncident> incidents)
    {
        var incidentIds = incidents.Select(i => i.Id).ToList();
        var coordinations = await _coordinations
            .Find(Builders<IncidentCoordination>.Filter.In(c => c.IncidentId, incidentIds))
            .ToListAsync();

        if (coordinations.Count == 0)
            return;

        var agencyIds = coordinations.Select(c => c.AgencyId).Distinct().ToList();
        var agencies = await _agencies
            .Find(Builders<RescueAgency>.Filter.In(a => a.Id, agencyIds))
            .ToListAsync();
        var agencyMap = agencies.ToDictionary(a => a.Id);

        var coordsByIncident = coordinations.GroupBy(c => c.IncidentId)
            .ToDictionary(g => g.Key, g => g.ToList());

        foreach (var incident in incidents)
        {
            if (coordsByIncident.TryGetValue(incident.Id, out var list))
            {
                foreach (var c in list)
                {
                    if (agencyMap.TryGetValue(c.AgencyId, out var agency))
                        c.Agency = agency;
                }
                incident.Coordinations = list;
            }
        }
    }

    private async Task PopulateCoordinationRefsAsync(List<IncidentCoordination> coordinations)
    {
        if (coordinations.Count == 0)
            return;

        var incidentIds = coordinations.Select(c => c.IncidentId).Distinct().ToList();
        var agencyIds = coordinations.Select(c => c.AgencyId).Distinct().ToList();

        var incidents = await _incidents
            .Find(Builders<DisasterIncident>.Filter.In(i => i.Id, incidentIds))
            .ToListAsync();
        var agencies = await _agencies
            .Find(Builders<RescueAgency>.Filter.In(a => a.Id, agencyIds))
            .ToListAsync();

        var incidentMap = incidents.ToDictionary(i => i.Id);
        var agencyMap = agencies.ToDictionary(a => a.Id);

        foreach (var c in coordinations)
        {
            if (incidentMap.TryGetValue(c.IncidentId, out var incident))
                c.Incident = incident;
            if (agencyMap.TryGetValue(c.AgencyId, out var agency))
                c.Agency = agency;
        }
    }

    private class SequenceCounter
    {
        [BsonId]
        public string Id { get; set; } = string.Empty;
        public int Seq { get; set; }
    }
}

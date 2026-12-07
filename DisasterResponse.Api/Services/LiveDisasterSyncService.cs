using System.Text.Json;
using DisasterResponse.Api.Data;
using DisasterResponse.Api.DTOs;
using DisasterResponse.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace DisasterResponse.Api.Services;

public class LiveDisasterSyncService
{
    public const string EonetUrl = "https://eonet.gsfc.nasa.gov/api/v3/events?status=open&limit=20";
    public const string UsgsUrl = "https://earthquake.usgs.gov/fdsnws/event/1/query?format=geojson&limit=15&minmagnitude=4.0";

    private readonly AppDbContext _db;
    private readonly IHttpClientFactory _httpClientFactory;

    public LiveDisasterSyncService(AppDbContext db, IHttpClientFactory httpClientFactory)
    {
        _db = db;
        _httpClientFactory = httpClientFactory;
    }

    public async Task<LiveSyncResultDto> SyncAllAsync(int triggeredByUserId, CancellationToken ct = default)
    {
        var client = _httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(15);
        client.DefaultRequestHeaders.UserAgent.ParseAdd("DisasterResponseApp/1.0");

        var parsedIncidents = new List<DisasterIncident>();
        var eonetFetched = 0;
        var usgsFetched = 0;

        try
        {
            var eonetJson = await client.GetStringAsync(EonetUrl, ct);
            var eonetList = ParseEonetEvents(eonetJson, triggeredByUserId);
            eonetFetched = eonetList.Count;
            parsedIncidents.AddRange(eonetList);
        }
        catch
        {
            // Continue with USGS if EONET is temporarily unreachable
        }

        try
        {
            var usgsJson = await client.GetStringAsync(UsgsUrl, ct);
            var usgsList = ParseUsgsFeatures(usgsJson, triggeredByUserId);
            usgsFetched = usgsList.Count;
            parsedIncidents.AddRange(usgsList);
        }
        catch
        {
            // Continue with whatever was fetched
        }

        var existingIds = await _db.DisasterIncidents
            .Where(i => i.ExternalEventId != null)
            .Select(i => i.ExternalEventId!)
            .ToHashSetAsync(ct);

        var toAdd = new List<DisasterIncident>();
        var eonetAdded = 0;
        var usgsAdded = 0;

        foreach (var item in parsedIncidents)
        {
            if (item.ExternalEventId is null || existingIds.Contains(item.ExternalEventId))
                continue;

            existingIds.Add(item.ExternalEventId);
            toAdd.Add(item);

            if (item.ExternalEventId.StartsWith("EONET:", StringComparison.Ordinal))
                eonetAdded++;
            else if (item.ExternalEventId.StartsWith("USGS:", StringComparison.Ordinal))
                usgsAdded++;
        }

        if (toAdd.Count > 0)
        {
            _db.DisasterIncidents.AddRange(toAdd);
            await _db.SaveChangesAsync(ct);
        }

        return new LiveSyncResultDto(toAdd.Count, eonetAdded, usgsAdded, eonetFetched + usgsFetched);
    }

    public static List<DisasterIncident> ParseEonetEvents(string json, int userId)
    {
        var results = new List<DisasterIncident>();
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("events", out var eventsEl))
            return results;

        foreach (var ev in eventsEl.EnumerateArray())
        {
            var id = ev.TryGetProperty("id", out var idEl) ? idEl.GetString() : null;
            var title = ev.TryGetProperty("title", out var titleEl) ? titleEl.GetString() : null;
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(title))
                continue;

            var category = "Natural Event";
            if (ev.TryGetProperty("categories", out var catsEl) && catsEl.GetArrayLength() > 0)
            {
                category = catsEl[0].TryGetProperty("title", out var catTitle)
                    ? catTitle.GetString() ?? category
                    : category;
            }

            if (!ev.TryGetProperty("geometry", out var geomArray) || geomArray.GetArrayLength() == 0)
                continue;

            var latestGeom = geomArray[geomArray.GetArrayLength() - 1];
            if (!TryExtractPointCoordinates(latestGeom, out var lat, out var lng))
                continue;

            var reportedAt = DateTime.UtcNow;
            if (latestGeom.TryGetProperty("date", out var dateEl) &&
                DateTime.TryParse(dateEl.GetString(), out var parsedDate))
            {
                reportedAt = parsedDate.ToUniversalTime();
            }

            var mappedType = MapEonetCategory(category);
            var severity = mappedType is "Cyclone" or "Volcano" or "Flood"
                ? IncidentSeverity.High
                : IncidentSeverity.Medium;

            results.Add(new DisasterIncident
            {
                ExternalEventId = $"EONET:{id}",
                Title = title,
                DisasterType = mappedType,
                Severity = severity,
                Status = IncidentStatus.Reported,
                Description = $"Live natural event synced from NASA EONET ({category}).",
                Address = $"Lat {lat:F2}, Lng {lng:F2}",
                Latitude = Math.Round(lat, 4),
                Longitude = Math.Round(lng, 4),
                ReportedByUserId = userId,
                ReportedByName = "NASA EONET",
                ReportedAt = reportedAt
            });
        }

        return results;
    }

    public static List<DisasterIncident> ParseUsgsFeatures(string json, int userId)
    {
        var results = new List<DisasterIncident>();
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("features", out var featuresEl))
            return results;

        foreach (var feat in featuresEl.EnumerateArray())
        {
            var id = feat.TryGetProperty("id", out var idEl) ? idEl.GetString() : null;
            if (string.IsNullOrWhiteSpace(id))
                continue;

            if (!feat.TryGetProperty("properties", out var props))
                continue;

            var title = props.TryGetProperty("title", out var titleEl) ? titleEl.GetString() : null;
            var place = props.TryGetProperty("place", out var placeEl) ? placeEl.GetString() : "Unknown Location";
            var mag = props.TryGetProperty("mag", out var magEl) && magEl.ValueKind == JsonValueKind.Number
                ? magEl.GetDouble()
                : 0.0;

            if (string.IsNullOrWhiteSpace(title))
                continue;

            if (!feat.TryGetProperty("geometry", out var geom) ||
                !TryExtractPointCoordinates(geom, out var lat, out var lng))
                continue;

            var reportedAt = DateTime.UtcNow;
            if (props.TryGetProperty("time", out var timeEl) && timeEl.ValueKind == JsonValueKind.Number)
            {
                reportedAt = DateTimeOffset.FromUnixTimeMilliseconds(timeEl.GetInt64()).UtcDateTime;
            }

            results.Add(new DisasterIncident
            {
                ExternalEventId = $"USGS:{id}",
                Title = title,
                DisasterType = "Earthquake",
                Severity = MapMagnitudeToSeverity(mag),
                Status = IncidentStatus.Reported,
                Description = $"Magnitude {mag:F1} earthquake reported by USGS near {place}.",
                Address = place ?? $"Lat {lat:F2}, Lng {lng:F2}",
                Latitude = Math.Round(lat, 4),
                Longitude = Math.Round(lng, 4),
                ReportedByUserId = userId,
                ReportedByName = "USGS Earthquake Feed",
                ReportedAt = reportedAt
            });
        }

        return results;
    }

    public static IncidentSeverity MapMagnitudeToSeverity(double mag) => mag switch
    {
        >= 6.0 => IncidentSeverity.Critical,
        >= 5.0 => IncidentSeverity.High,
        >= 4.0 => IncidentSeverity.Medium,
        _ => IncidentSeverity.Low
    };

    private static string MapEonetCategory(string category) => category.ToLowerInvariant() switch
    {
        var c when c.Contains("wildfire") || c.Contains("fire") => "Fire",
        var c when c.Contains("flood") => "Flood",
        var c when c.Contains("storm") => "Cyclone",
        var c when c.Contains("landslide") => "Landslide",
        var c when c.Contains("volcano") => "Volcano",
        var c when c.Contains("earthquake") => "Earthquake",
        _ => category
    };

    private static bool TryExtractPointCoordinates(JsonElement geom, out double lat, out double lng)
    {
        lat = 0;
        lng = 0;
        if (!geom.TryGetProperty("type", out var typeEl) || typeEl.GetString() != "Point")
            return false;
        if (!geom.TryGetProperty("coordinates", out var coords) || coords.GetArrayLength() < 2)
            return false;

        lng = coords[0].GetDouble();
        lat = coords[1].GetDouble();
        return true;
    }
}

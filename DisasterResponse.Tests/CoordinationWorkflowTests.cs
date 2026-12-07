using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DisasterResponse.Api.Data;
using DisasterResponse.Api.DTOs;
using DisasterResponse.Api.Models;
using DisasterResponse.Api.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DisasterResponse.Tests;

public class CoordinationWorkflowTests : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly WebApplicationFactory<Program> _factory;

    public CoordinationWorkflowTests(WebApplicationFactory<Program> factory)
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
                if (descriptor != null) services.Remove(descriptor);

                services.AddDbContext<AppDbContext>(options => options.UseSqlite(connection));
            });
        });
    }

    [Fact]
    public void GeoService_CalculatesExpectedHaversineDistance()
    {
        // Connaught Place (28.6315, 77.2167) to ITO Barrage (28.6289, 77.2495) ~ 3.2 km
        var distance = GeoService.CalculateDistanceKm(28.6315, 77.2167, 28.6289, 77.2495);
        Assert.InRange(distance, 2.8, 3.6);
    }

    [Fact]
    public async Task PublicSearch_ReturnsOnlyVerifiedAgencies_SortedByDistance()
    {
        var client = _factory.CreateClient();
        var agencies = await client.GetFromJsonAsync<List<AgencyDto>>(
            "/api/agencies/search?lat=28.6289&lng=77.2495&maxDistanceKm=50", JsonOptions);

        Assert.NotNull(agencies);
        Assert.Equal(4, agencies.Count); // 4 verified seeded agencies, 1 pending excluded
        Assert.All(agencies, a => Assert.Equal("Verified", a.VerificationStatus));

        // Closest to ITO Barrage should be Yamuna Riverfront Flood Rescue (0 km)
        Assert.Equal("Yamuna Riverfront Flood Rescue", agencies[0].OrganizationName);
        Assert.Equal(0, agencies[0].DistanceKm);
    }

    [Fact]
    public async Task EndToEndWorkflow_RegisterVerifyReportSearchCoordinateDispatch()
    {
        var client = _factory.CreateClient();

        // 1. Register a new Rescue Agency (starts Pending)
        var regReq = new RegisterAgencyRequest(
            "Alpine Rescue Lead",
            "alpine@rescue.org",
            "Agency@123",
            "Alpine Mountain & Flood Rescue",
            "REG-ALP-777",
            "Vikram Singh",
            "+91-11-9999-0001",
            "Noida Sector 18",
            28.5700,
            77.3200,
            "Water Rescue,Medical",
            "Flood,Landslide",
            "3 Rescue Boats, 12 Medics",
            12
        );
        var regResp = await client.PostAsJsonAsync("/api/auth/register-agency", regReq, JsonOptions);
        Assert.Equal(HttpStatusCode.Created, regResp.StatusCode);
        var agencyAuth = await regResp.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(agencyAuth?.AgencyId);

        // 2. Verify pending agency is NOT in public search yet
        var beforeVerify = await client.GetFromJsonAsync<List<AgencyDto>>("/api/agencies/search", JsonOptions);
        Assert.DoesNotContain(beforeVerify!, a => a.Id == agencyAuth!.AgencyId);

        // 3. Sign in as Administrator and verify the agency
        var adminLogin = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("admin@disasterresponse.gov", "Admin@123"), JsonOptions);
        adminLogin.EnsureSuccessStatusCode();
        var adminAuth = await adminLogin.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminAuth!.Token);
        var verifyResp = await client.PatchAsJsonAsync(
            $"/api/agencies/{agencyAuth!.AgencyId}/verify",
            new VerifyAgencyRequest(VerificationStatus.Verified),
            JsonOptions);
        verifyResp.EnsureSuccessStatusCode();

        // 4. Confirm agency now appears in public search
        var afterVerify = await client.GetFromJsonAsync<List<AgencyDto>>("/api/agencies/search", JsonOptions);
        Assert.Contains(afterVerify!, a => a.Id == agencyAuth.AgencyId);

        // 5. Sign in as Authorized Authority, report an incident, and coordinate the agency
        var authLogin = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("authority@disasterresponse.gov", "Authority@123"), JsonOptions);
        authLogin.EnsureSuccessStatusCode();
        var authorityAuth = await authLogin.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authorityAuth!.Token);
        var incResp = await client.PostAsJsonAsync("/api/incidents", new CreateIncidentRequest(
            "Sector 18 Canal Breach",
            "Flood",
            IncidentSeverity.Critical,
            "Canal embankment breached near Sector 18.",
            "Noida Sector 18",
            28.5710,
            77.3210
        ), JsonOptions);
        Assert.Equal(HttpStatusCode.Created, incResp.StatusCode);
        var incident = await incResp.Content.ReadFromJsonAsync<IncidentDto>(JsonOptions);

        var coordResp = await client.PostAsJsonAsync("/api/coordinations", new CreateCoordinationRequest(
            incident!.Id,
            agencyAuth.AgencyId!.Value,
            "Deploy rescue boats immediately"
        ), JsonOptions);
        Assert.Equal(HttpStatusCode.Created, coordResp.StatusCode);
        var coord = await coordResp.Content.ReadFromJsonAsync<CoordinationDto>(JsonOptions);
        Assert.Equal("Requested", coord!.Status);

        // 6. Rescue agency updates availability and marks mission Dispatched
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", agencyAuth.Token);
        var availResp = await client.PatchAsJsonAsync("/api/agencies/me/availability",
            new UpdateAvailabilityRequest(AvailabilityStatus.BusyOnMission), JsonOptions);
        availResp.EnsureSuccessStatusCode();

        var dispatchResp = await client.PatchAsJsonAsync($"/api/coordinations/{coord.Id}/status",
            new UpdateCoordinationStatusRequest(CoordinationStatus.Dispatched, "En route with 3 boats"), JsonOptions);
        dispatchResp.EnsureSuccessStatusCode();
        var updatedCoord = await dispatchResp.Content.ReadFromJsonAsync<CoordinationDto>(JsonOptions);
        Assert.Equal("Dispatched", updatedCoord!.Status);

        // Verify incident transitioned to InProgress
        var updatedIncident = await client.GetFromJsonAsync<IncidentDto>($"/api/incidents/{incident.Id}", JsonOptions);
        Assert.Equal("InProgress", updatedIncident!.Status);
    }

    [Fact]
    public void LiveDisasterSyncService_ParsesEonetAndUsgsFeedsCorrectly()
    {
        var eonetJson = """
        {
          "events": [
            {
              "id": "EONET_9991",
              "title": "Wildfire - Northern Ridge",
              "categories": [{ "title": "Wildfires" }],
              "geometry": [{ "date": "2026-12-03T10:00:00Z", "type": "Point", "coordinates": [77.5946, 12.9716] }]
            }
          ]
        }
        """;

        var usgsJson = """
        {
          "features": [
            {
              "id": "us7000abcd",
              "properties": { "title": "M 6.2 - 15km NE of Coast", "place": "15km NE of Coast", "mag": 6.2, "time": 1796292000000 },
              "geometry": { "type": "Point", "coordinates": [140.1234, 35.5678, 10.0] }
            }
          ]
        }
        """;

        var eonet = LiveDisasterSyncService.ParseEonetEvents(eonetJson, 1);
        Assert.Single(eonet);
        Assert.Equal("EONET:EONET_9991", eonet[0].ExternalEventId);
        Assert.Equal("Fire", eonet[0].DisasterType);
        Assert.Equal(12.9716, eonet[0].Latitude);
        Assert.Equal(77.5946, eonet[0].Longitude);

        var usgs = LiveDisasterSyncService.ParseUsgsFeatures(usgsJson, 1);
        Assert.Single(usgs);
        Assert.Equal("USGS:us7000abcd", usgs[0].ExternalEventId);
        Assert.Equal("Earthquake", usgs[0].DisasterType);
        Assert.Equal(IncidentSeverity.Critical, usgs[0].Severity);
        Assert.Equal(35.5678, usgs[0].Latitude);
        Assert.Equal(140.1234, usgs[0].Longitude);
    }
}

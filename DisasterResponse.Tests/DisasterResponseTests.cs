using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DisasterResponse.Api.Data;
using DisasterResponse.Api.DTOs;
using DisasterResponse.Api.Models;
using DisasterResponse.Api.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DisasterResponse.Tests;

public class DisasterResponseApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"dr_test_{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
            if (descriptor != null)
                services.Remove(descriptor);

            services.AddDbContext<AppDbContext>(options =>
                options.UseSqlite($"Data Source={_dbPath}"));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (File.Exists(_dbPath))
        {
            try { File.Delete(_dbPath); } catch { }
        }
    }
}

public class DisasterResponseTests : IClassFixture<DisasterResponseApiFactory>
{
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public DisasterResponseTests(DisasterResponseApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public void GeoService_Calculates_Accurate_Haversine_Distance()
    {
        // Connaught Place (28.6315, 77.2167) to ITO Barrage (28.6289, 77.2495) is ~3.2 km
        var km = GeoService.CalculateDistanceKm(28.6315, 77.2167, 28.6289, 77.2495);
        Assert.InRange(km, 2.5, 4.0);
    }

    [Fact]
    public async Task Search_Excludes_Pending_Agencies_By_Default()
    {
        var agencies = await _client.GetFromJsonAsync<List<AgencyDto>>("/api/agencies/search", JsonOpts);
        Assert.NotNull(agencies);
        Assert.NotEmpty(agencies);
        Assert.All(agencies, a => Assert.Equal("Verified", a.VerificationStatus));
        Assert.DoesNotContain(agencies, a => a.OrganizationName.Contains("Highland Volunteer"));
    }

    [Fact]
    public async Task EndToEnd_Registration_Verification_Incident_And_Coordination_Flow()
    {
        // 1. Register a new rescue agency
        var uniqueEmail = $"unit_{Guid.NewGuid():N}@rescue.org";
        var regRes = await _client.PostAsJsonAsync("/api/auth/register-agency", new RegisterAgencyRequest(
            "Rapid Drone Recon",
            uniqueEmail,
            "StrongPass@123",
            "SkyEye Drone Rescue Unit",
            $"REG-DRN-{Random.Shared.Next(1000, 9999)}",
            "Aarav Mehta",
            "+91-98111-00000",
            "Noida Sector 18",
            28.5708,
            77.3261,
            "Aerial Search,Thermal Mapping",
            "Flood,Earthquake",
            "6 Thermal Drones, 2 Command Vans",
            10
        ));
        Assert.Equal(HttpStatusCode.Created, regRes.StatusCode);
        var agencyAuth = await regRes.Content.ReadFromJsonAsync<AuthResponse>(JsonOpts);
        Assert.NotNull(agencyAuth?.AgencyId);

        // 2. Verify it is NOT yet in public search
        var beforeVerify = await _client.GetFromJsonAsync<List<AgencyDto>>("/api/agencies/search", JsonOpts);
        Assert.DoesNotContain(beforeVerify!, a => a.Id == agencyAuth!.AgencyId);

        // 3. Admin logs in and verifies the new agency
        var adminLogin = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("admin@disasterresponse.gov", "Admin@123"));
        adminLogin.EnsureSuccessStatusCode();
        var adminAuth = await adminLogin.Content.ReadFromJsonAsync<AuthResponse>(JsonOpts);

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminAuth!.Token);
        var verifyRes = await _client.PatchAsJsonAsync($"/api/agencies/{agencyAuth!.AgencyId}/verify",
            new VerifyAgencyRequest(VerificationStatus.Verified));
        verifyRes.EnsureSuccessStatusCode();

        // 4. Now it appears in public search filtered by service
        _client.DefaultRequestHeaders.Authorization = null;
        var afterVerify = await _client.GetFromJsonAsync<List<AgencyDto>>(
            "/api/agencies/search?lat=28.5700&lng=77.3200&maxDistanceKm=10&service=Thermal", JsonOpts);
        Assert.Contains(afterVerify!, a => a.Id == agencyAuth.AgencyId);

        // 5. Authority logs in, reports an incident, and coordinates the agency
        var authLogin = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("authority@disasterresponse.gov", "Authority@123"));
        authLogin.EnsureSuccessStatusCode();
        var authorityAuth = await authLogin.Content.ReadFromJsonAsync<AuthResponse>(JsonOpts);

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authorityAuth!.Token);
        var incRes = await _client.PostAsJsonAsync("/api/incidents", new CreateIncidentRequest(
            "Test Embankment Breach",
            "Flood",
            IncidentSeverity.Critical,
            "Breach reported near Sector 18 bridge.",
            "Sector 18 Bridge",
            28.5710,
            77.3250
        ));
        Assert.Equal(HttpStatusCode.Created, incRes.StatusCode);
        var incident = await incRes.Content.ReadFromJsonAsync<IncidentDto>(JsonOpts);

        var coordRes = await _client.PostAsJsonAsync("/api/coordinations", new CreateCoordinationRequest(
            incident!.Id,
            agencyAuth.AgencyId!.Value,
            "Deploy thermal drones immediately."
        ));
        Assert.Equal(HttpStatusCode.Created, coordRes.StatusCode);
        var coord = await coordRes.Content.ReadFromJsonAsync<CoordinationDto>(JsonOpts);
        Assert.Equal("Requested", coord!.Status);

        // 6. Agency updates its availability and coordination status
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", agencyAuth.Token);
        var availRes = await _client.PatchAsJsonAsync("/api/agencies/me/availability",
            new UpdateAvailabilityRequest(AvailabilityStatus.BusyOnMission));
        availRes.EnsureSuccessStatusCode();

        var statusRes = await _client.PatchAsJsonAsync($"/api/coordinations/{coord.Id}/status",
            new UpdateCoordinationStatusRequest(CoordinationStatus.Dispatched, "Drones airborne."));
        statusRes.EnsureSuccessStatusCode();
        var updatedCoord = await statusRes.Content.ReadFromJsonAsync<CoordinationDto>(JsonOpts);
        Assert.Equal("Dispatched", updatedCoord!.Status);
    }
}

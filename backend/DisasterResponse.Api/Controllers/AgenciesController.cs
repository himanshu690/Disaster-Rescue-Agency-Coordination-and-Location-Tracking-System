using System.Security.Claims;
using DisasterResponse.Api.Data;
using DisasterResponse.Api.DTOs;
using DisasterResponse.Api.Models;
using DisasterResponse.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DisasterResponse.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AgenciesController : ControllerBase
{
    private readonly IDataStore _store;

    public AgenciesController(IDataStore store)
    {
        _store = store;
    }

    [HttpGet("search")]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<AgencyDto>>> Search(
        [FromQuery] double? lat,
        [FromQuery] double? lng,
        [FromQuery] double? maxDistanceKm,
        [FromQuery] string? service,
        [FromQuery] string? disasterType,
        [FromQuery] AvailabilityStatus? availability,
        [FromQuery] VerificationStatus? verificationStatus,
        [FromQuery] bool includeUnverified = false)
    {
        var isAdmin = User.IsInRole(UserRole.Administrator.ToString());
        VerificationStatus? effectiveVerification = (!isAdmin || !includeUnverified)
            ? VerificationStatus.Verified
            : verificationStatus;

        var agencies = await _store.GetAgenciesAsync(effectiveVerification, availability);

        var results = agencies
            .Where(a => GeoService.CsvContainsToken(a.ServicesCsv, service))
            .Where(a => GeoService.CsvContainsToken(a.DisasterTypesCsv, disasterType))
            .Select(a =>
            {
                double? distance = (lat.HasValue && lng.HasValue)
                    ? GeoService.CalculateDistanceKm(lat.Value, lng.Value, a.Latitude, a.Longitude)
                    : null;
                return ToDto(a, distance);
            })
            .Where(dto => !maxDistanceKm.HasValue || !dto.DistanceKm.HasValue || dto.DistanceKm.Value <= maxDistanceKm.Value)
            .OrderBy(dto => dto.DistanceKm ?? double.MaxValue)
            .ThenBy(dto => dto.AvailabilityStatus)
            .ThenBy(dto => dto.OrganizationName)
            .ToList();

        return Ok(results);
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<AgencyDto>> GetById(int id)
    {
        var agency = await _store.GetAgencyByIdAsync(id);
        if (agency is null)
            return NotFound();

        if (agency.VerificationStatus != VerificationStatus.Verified && !User.IsInRole(UserRole.Administrator.ToString()))
            return Forbid();

        return Ok(ToDto(agency, null));
    }

    [HttpGet("me")]
    [Authorize(Roles = nameof(UserRole.RescueAgency))]
    public async Task<ActionResult<AgencyDto>> GetMine()
    {
        var userId = GetCurrentUserId();
        var agency = await _store.GetAgencyByUserIdAsync(userId);
        if (agency is null)
            return NotFound(new { message = "Agency profile not found." });

        return Ok(ToDto(agency, null));
    }

    [HttpPut("me")]
    [Authorize(Roles = nameof(UserRole.RescueAgency))]
    public async Task<ActionResult<AgencyDto>> UpdateMine([FromBody] UpdateAgencyProfileRequest req)
    {
        var userId = GetCurrentUserId();
        var agency = await _store.GetAgencyByUserIdAsync(userId);
        if (agency is null)
            return NotFound(new { message = "Agency profile not found." });

        agency.OrganizationName = req.OrganizationName.Trim();
        agency.ContactPerson = req.ContactPerson.Trim();
        agency.Phone = req.Phone.Trim();
        agency.Address = req.Address.Trim();
        agency.Latitude = req.Latitude;
        agency.Longitude = req.Longitude;
        agency.ServicesCsv = req.ServicesCsv.Trim();
        agency.DisasterTypesCsv = req.DisasterTypesCsv.Trim();
        agency.ResourcesSummary = req.ResourcesSummary.Trim();
        agency.TeamSize = Math.Max(1, req.TeamSize);
        agency.LastStatusUpdatedAt = DateTime.UtcNow;

        await _store.UpdateAgencyAsync(agency);
        return Ok(ToDto(agency, null));
    }

    [HttpPatch("me/availability")]
    [Authorize(Roles = nameof(UserRole.RescueAgency))]
    public async Task<ActionResult<AgencyDto>> UpdateAvailability([FromBody] UpdateAvailabilityRequest req)
    {
        var userId = GetCurrentUserId();
        var agency = await _store.GetAgencyByUserIdAsync(userId);
        if (agency is null)
            return NotFound(new { message = "Agency profile not found." });

        agency.AvailabilityStatus = req.AvailabilityStatus;
        agency.LastStatusUpdatedAt = DateTime.UtcNow;

        await _store.UpdateAgencyAsync(agency);
        return Ok(ToDto(agency, null));
    }

    [HttpPatch("{id:int}/verify")]
    [Authorize(Roles = nameof(UserRole.Administrator))]
    public async Task<ActionResult<AgencyDto>> VerifyAgency(int id, [FromBody] VerifyAgencyRequest req)
    {
        var agency = await _store.GetAgencyByIdAsync(id);
        if (agency is null)
            return NotFound(new { message = "Agency not found." });

        agency.VerificationStatus = req.VerificationStatus;
        agency.VerifiedAt = req.VerificationStatus == VerificationStatus.Verified ? DateTime.UtcNow : null;
        agency.VerifiedByUserId = GetCurrentUserId();

        await _store.UpdateAgencyAsync(agency);
        return Ok(ToDto(agency, null));
    }

    private int GetCurrentUserId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    internal static AgencyDto ToDto(RescueAgency a, double? distanceKm) => new(
        a.Id,
        a.UserId,
        a.OrganizationName,
        a.RegistrationNumber,
        a.ContactPerson,
        a.Phone,
        a.Email,
        a.Address,
        a.Latitude,
        a.Longitude,
        GeoService.SplitCsv(a.ServicesCsv),
        GeoService.SplitCsv(a.DisasterTypesCsv),
        a.ResourcesSummary,
        a.TeamSize,
        a.VerificationStatus.ToString(),
        a.AvailabilityStatus.ToString(),
        a.VerifiedAt,
        a.LastStatusUpdatedAt,
        distanceKm
    );
}

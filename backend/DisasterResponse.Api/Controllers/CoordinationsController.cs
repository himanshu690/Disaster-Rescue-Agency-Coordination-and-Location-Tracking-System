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
[Authorize]
public class CoordinationsController : ControllerBase
{
    private readonly IDataStore _store;

    public CoordinationsController(IDataStore store)
    {
        _store = store;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CoordinationDto>>> GetAll(
        [FromQuery] int? incidentId,
        [FromQuery] int? agencyId)
    {
        var list = await _store.GetCoordinationsAsync(incidentId, agencyId);
        return Ok(list.Select(ToDto));
    }

    [HttpPost]
    [Authorize(Roles = $"{nameof(UserRole.AuthorizedAuthority)},{nameof(UserRole.Administrator)}")]
    public async Task<ActionResult<CoordinationDto>> Create([FromBody] CreateCoordinationRequest req)
    {
        var incident = await _store.GetIncidentByIdAsync(req.IncidentId, includeCoordinations: false);
        if (incident is null)
            return NotFound(new { message = "Incident not found." });

        var agency = await _store.GetAgencyByIdAsync(req.AgencyId);
        if (agency is null)
            return NotFound(new { message = "Rescue agency not found." });

        if (agency.VerificationStatus != VerificationStatus.Verified)
            return BadRequest(new { message = "Only verified rescue agencies can be coordinated." });

        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var userName = User.FindFirstValue(ClaimTypes.Name) ?? "Authorized Authority";
        var distanceKm = GeoService.CalculateDistanceKm(
            incident.Latitude, incident.Longitude,
            agency.Latitude, agency.Longitude);

        var coordination = new IncidentCoordination
        {
            IncidentId = incident.Id,
            AgencyId = agency.Id,
            CoordinatedByUserId = userId,
            CoordinatedByName = userName,
            Status = CoordinationStatus.Requested,
            Notes = req.Notes.Trim(),
            DistanceKm = distanceKm,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        if (incident.Status == IncidentStatus.Reported)
        {
            incident.Status = IncidentStatus.Coordinating;
            await _store.UpdateIncidentAsync(incident);
        }

        await _store.CreateCoordinationAsync(coordination);

        coordination.Incident = incident;
        coordination.Agency = agency;

        return CreatedAtAction(nameof(GetAll), new { incidentId = incident.Id }, ToDto(coordination));
    }

    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<CoordinationDto>> UpdateStatus(int id, [FromBody] UpdateCoordinationStatusRequest req)
    {
        var coordination = await _store.GetCoordinationByIdAsync(id);
        if (coordination is null)
            return NotFound(new { message = "Coordination record not found." });

        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var isAgencyOwner = User.IsInRole(nameof(UserRole.RescueAgency)) && coordination.Agency?.UserId == userId;
        var isAuthorityOrAdmin = User.IsInRole(nameof(UserRole.AuthorizedAuthority)) || User.IsInRole(nameof(UserRole.Administrator));

        if (!isAgencyOwner && !isAuthorityOrAdmin)
            return Forbid();

        coordination.Status = req.Status;
        if (!string.IsNullOrWhiteSpace(req.Notes))
            coordination.Notes = req.Notes.Trim();
        coordination.UpdatedAt = DateTime.UtcNow;

        if (coordination.Incident is not null && req.Status is CoordinationStatus.Dispatched or CoordinationStatus.OnSite)
        {
            if (coordination.Incident.Status is IncidentStatus.Reported or IncidentStatus.Coordinating)
            {
                coordination.Incident.Status = IncidentStatus.InProgress;
                await _store.UpdateIncidentAsync(coordination.Incident);
            }
        }

        await _store.UpdateCoordinationAsync(coordination);
        return Ok(ToDto(coordination));
    }

    private static CoordinationDto ToDto(IncidentCoordination c) => new(
        c.Id,
        c.IncidentId,
        c.Incident?.Title ?? $"Incident #{c.IncidentId}",
        c.AgencyId,
        c.Agency?.OrganizationName ?? $"Agency #{c.AgencyId}",
        c.Agency?.Phone ?? string.Empty,
        c.Agency?.AvailabilityStatus.ToString() ?? string.Empty,
        c.CoordinatedByName,
        c.Status.ToString(),
        c.Notes,
        c.DistanceKm,
        c.CreatedAt,
        c.UpdatedAt
    );
}

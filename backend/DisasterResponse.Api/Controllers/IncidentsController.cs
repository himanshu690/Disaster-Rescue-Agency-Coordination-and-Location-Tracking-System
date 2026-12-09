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
public class IncidentsController : ControllerBase
{
    private readonly IDataStore _store;

    public IncidentsController(IDataStore store)
    {
        _store = store;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<IncidentDto>>> GetAll([FromQuery] IncidentStatus? status)
    {
        var incidents = await _store.GetIncidentsAsync(status, includeCoordinations: true);
        return Ok(incidents.Select(ToDto));
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<IncidentDto>> GetById(int id)
    {
        var incident = await _store.GetIncidentByIdAsync(id, includeCoordinations: true);
        if (incident is null)
            return NotFound();

        return Ok(ToDto(incident));
    }

    [HttpPost]
    [Authorize(Roles = $"{nameof(UserRole.AuthorizedAuthority)},{nameof(UserRole.Administrator)}")]
    public async Task<ActionResult<IncidentDto>> Create([FromBody] CreateIncidentRequest req)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var userName = User.FindFirstValue(ClaimTypes.Name) ?? "Authorized Authority";

        var incident = new DisasterIncident
        {
            Title = req.Title.Trim(),
            DisasterType = req.DisasterType.Trim(),
            Severity = req.Severity,
            Status = IncidentStatus.Reported,
            Description = req.Description.Trim(),
            Address = req.Address.Trim(),
            Latitude = req.Latitude,
            Longitude = req.Longitude,
            ReportedByUserId = userId,
            ReportedByName = userName,
            ReportedAt = DateTime.UtcNow
        };

        await _store.CreateIncidentAsync(incident);

        return CreatedAtAction(nameof(GetById), new { id = incident.Id }, ToDto(incident));
    }

    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = $"{nameof(UserRole.AuthorizedAuthority)},{nameof(UserRole.Administrator)}")]
    public async Task<ActionResult<IncidentDto>> UpdateStatus(int id, [FromBody] UpdateIncidentStatusRequest req)
    {
        var incident = await _store.GetIncidentByIdAsync(id, includeCoordinations: true);
        if (incident is null)
            return NotFound(new { message = "Incident not found." });

        incident.Status = req.Status;
        incident.ResolvedAt = req.Status == IncidentStatus.Resolved ? DateTime.UtcNow : null;

        await _store.UpdateIncidentAsync(incident);
        return Ok(ToDto(incident));
    }

    [HttpPost("sync-live")]
    [Authorize(Roles = $"{nameof(UserRole.AuthorizedAuthority)},{nameof(UserRole.Administrator)}")]
    public async Task<ActionResult<LiveSyncResultDto>> SyncLiveDisasters(
        [FromServices] LiveDisasterSyncService syncService,
        CancellationToken ct)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await syncService.SyncAllAsync(userId, ct);
        return Ok(result);
    }

    internal static IncidentDto ToDto(DisasterIncident i) => new(
        i.Id,
        i.Title,
        i.DisasterType,
        i.Severity.ToString(),
        i.Status.ToString(),
        i.Description,
        i.Address,
        i.Latitude,
        i.Longitude,
        i.ReportedByUserId,
        i.ReportedByName,
        i.ReportedAt,
        i.ResolvedAt,
        i.Coordinations
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new CoordinationDto(
                c.Id,
                c.IncidentId,
                i.Title,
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
            ))
            .ToList()
    );
}

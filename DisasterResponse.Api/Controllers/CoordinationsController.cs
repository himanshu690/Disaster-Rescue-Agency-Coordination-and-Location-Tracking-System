using System.Security.Claims;
using DisasterResponse.Api.Data;
using DisasterResponse.Api.DTOs;
using DisasterResponse.Api.Models;
using DisasterResponse.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DisasterResponse.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CoordinationsController : ControllerBase
{
    private readonly AppDbContext _db;

    public CoordinationsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CoordinationDto>>> GetAll(
        [FromQuery] int? incidentId,
        [FromQuery] int? agencyId)
    {
        var query = _db.IncidentCoordinations
            .AsNoTracking()
            .Include(c => c.Incident)
            .Include(c => c.Agency)
            .AsQueryable();

        if (incidentId.HasValue)
            query = query.Where(c => c.IncidentId == incidentId.Value);

        if (agencyId.HasValue)
            query = query.Where(c => c.AgencyId == agencyId.Value);

        var list = await query.OrderByDescending(c => c.CreatedAt).ToListAsync();

        return Ok(list.Select(ToDto));
    }

    [HttpPost]
    [Authorize(Roles = $"{nameof(UserRole.AuthorizedAuthority)},{nameof(UserRole.Administrator)}")]
    public async Task<ActionResult<CoordinationDto>> Create([FromBody] CreateCoordinationRequest req)
    {
        var incident = await _db.DisasterIncidents.FirstOrDefaultAsync(i => i.Id == req.IncidentId);
        if (incident is null)
            return NotFound(new { message = "Incident not found." });

        var agency = await _db.RescueAgencies.FirstOrDefaultAsync(a => a.Id == req.AgencyId);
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
        }

        _db.IncidentCoordinations.Add(coordination);
        await _db.SaveChangesAsync();

        coordination.Incident = incident;
        coordination.Agency = agency;

        return CreatedAtAction(nameof(GetAll), new { incidentId = incident.Id }, ToDto(coordination));
    }

    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<CoordinationDto>> UpdateStatus(int id, [FromBody] UpdateCoordinationStatusRequest req)
    {
        var coordination = await _db.IncidentCoordinations
            .Include(c => c.Incident)
            .Include(c => c.Agency)
            .FirstOrDefaultAsync(c => c.Id == id);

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
                coordination.Incident.Status = IncidentStatus.InProgress;
        }

        await _db.SaveChangesAsync();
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

using DisasterResponse.Api.Data;
using DisasterResponse.Api.DTOs;
using DisasterResponse.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DisasterResponse.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AdminController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("stats")]
    [AllowAnonymous]
    public async Task<ActionResult<DashboardStatsDto>> GetStats()
    {
        var totalAgencies = await _db.RescueAgencies.CountAsync();
        var verifiedAgencies = await _db.RescueAgencies.CountAsync(a => a.VerificationStatus == VerificationStatus.Verified);
        var pendingVerifications = await _db.RescueAgencies.CountAsync(a => a.VerificationStatus == VerificationStatus.Pending);
        var availableAgencies = await _db.RescueAgencies.CountAsync(a =>
            a.VerificationStatus == VerificationStatus.Verified &&
            a.AvailabilityStatus == AvailabilityStatus.Available);
        var busyAgencies = await _db.RescueAgencies.CountAsync(a =>
            a.VerificationStatus == VerificationStatus.Verified &&
            a.AvailabilityStatus == AvailabilityStatus.BusyOnMission);

        var totalIncidents = await _db.DisasterIncidents.CountAsync();
        var activeIncidents = await _db.DisasterIncidents.CountAsync(i => i.Status != IncidentStatus.Resolved);
        var activeCoordinations = await _db.IncidentCoordinations.CountAsync(c =>
            c.Status != CoordinationStatus.Completed &&
            c.Status != CoordinationStatus.Cancelled);

        return Ok(new DashboardStatsDto(
            totalAgencies,
            verifiedAgencies,
            pendingVerifications,
            availableAgencies,
            busyAgencies,
            activeIncidents,
            totalIncidents,
            activeCoordinations
        ));
    }

    [HttpGet("users")]
    [Authorize(Roles = nameof(UserRole.Administrator))]
    public async Task<ActionResult<IEnumerable<UserDto>>> GetUsers()
    {
        var users = await _db.Users
            .AsNoTracking()
            .OrderByDescending(u => u.CreatedAt)
            .Select(u => new UserDto(
                u.Id,
                u.FullName,
                u.Email,
                u.Role.ToString(),
                u.IsActive,
                u.CreatedAt
            ))
            .ToListAsync();

        return Ok(users);
    }

    [HttpPatch("users/{id:int}/toggle-active")]
    [Authorize(Roles = nameof(UserRole.Administrator))]
    public async Task<ActionResult<UserDto>> ToggleActive(int id)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user is null)
            return NotFound();

        user.IsActive = !user.IsActive;
        await _db.SaveChangesAsync();

        return Ok(new UserDto(
            user.Id,
            user.FullName,
            user.Email,
            user.Role.ToString(),
            user.IsActive,
            user.CreatedAt
        ));
    }
}

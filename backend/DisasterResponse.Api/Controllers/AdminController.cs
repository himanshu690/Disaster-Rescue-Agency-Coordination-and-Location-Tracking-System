using DisasterResponse.Api.Data;
using DisasterResponse.Api.DTOs;
using DisasterResponse.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DisasterResponse.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AdminController : ControllerBase
{
    private readonly IDataStore _store;

    public AdminController(IDataStore store)
    {
        _store = store;
    }

    [HttpGet("stats")]
    [AllowAnonymous]
    public async Task<ActionResult<DashboardStatsDto>> GetStats()
    {
        var totalAgencies = (int)await _store.CountAgenciesAsync();
        var verifiedAgencies = (int)await _store.CountAgenciesAsync(VerificationStatus.Verified);
        var pendingVerifications = (int)await _store.CountAgenciesAsync(VerificationStatus.Pending);
        var availableAgencies = (int)await _store.CountAgenciesAsync(
            VerificationStatus.Verified,
            AvailabilityStatus.Available);
        var busyAgencies = (int)await _store.CountAgenciesAsync(
            VerificationStatus.Verified,
            AvailabilityStatus.BusyOnMission);

        var (totalIncidents, activeIncidents) = await _store.GetIncidentCountsAsync();
        var activeCoordinations = (int)await _store.CountActiveCoordinationsAsync();

        return Ok(new DashboardStatsDto(
            totalAgencies,
            verifiedAgencies,
            pendingVerifications,
            availableAgencies,
            busyAgencies,
            (int)activeIncidents,
            (int)totalIncidents,
            activeCoordinations
        ));
    }

    [HttpGet("users")]
    [Authorize(Roles = nameof(UserRole.Administrator))]
    public async Task<ActionResult<IEnumerable<UserDto>>> GetUsers()
    {
        var users = await _store.GetUsersOrderedByCreatedAtDescAsync();
        return Ok(users.Select(u => new UserDto(
            u.Id,
            u.FullName,
            u.Email,
            u.Role.ToString(),
            u.IsActive,
            u.CreatedAt
        )));
    }

    [HttpPatch("users/{id:int}/toggle-active")]
    [Authorize(Roles = nameof(UserRole.Administrator))]
    public async Task<ActionResult<UserDto>> ToggleActive(int id)
    {
        var user = await _store.GetUserByIdAsync(id);
        if (user is null)
            return NotFound();

        user.IsActive = !user.IsActive;
        await _store.UpdateUserAsync(user);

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

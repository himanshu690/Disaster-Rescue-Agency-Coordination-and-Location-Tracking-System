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
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly TokenService _tokenService;

    public AuthController(AppDbContext db, TokenService tokenService)
    {
        _db = db;
        _tokenService = tokenService;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest req)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        var user = await _db.Users
            .Include(u => u.RescueAgency)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == email);

        if (user is null || !user.IsActive || !TokenService.VerifyPassword(req.Password, user.PasswordHash))
            return Unauthorized(new { message = "Invalid email or password." });

        var token = _tokenService.CreateToken(user);
        return Ok(new AuthResponse(
            token,
            user.Id,
            user.FullName,
            user.Email,
            user.Role.ToString(),
            user.RescueAgency?.Id
        ));
    }

    [HttpPost("register-authority")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> RegisterAuthority([FromBody] RegisterAuthorityRequest req)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Email.ToLower() == email))
            return Conflict(new { message = "An account with this email already exists." });

        var user = new User
        {
            FullName = req.FullName.Trim(),
            Email = email,
            PasswordHash = TokenService.HashPassword(req.Password),
            Role = UserRole.AuthorizedAuthority,
            IsActive = true
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var token = _tokenService.CreateToken(user);
        return CreatedAtAction(nameof(Login), new AuthResponse(
            token, user.Id, user.FullName, user.Email, user.Role.ToString(), null
        ));
    }

    [HttpPost("register-agency")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> RegisterAgency([FromBody] RegisterAgencyRequest req)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Email.ToLower() == email))
            return Conflict(new { message = "An account with this email already exists." });

        var user = new User
        {
            FullName = req.FullName.Trim(),
            Email = email,
            PasswordHash = TokenService.HashPassword(req.Password),
            Role = UserRole.RescueAgency,
            IsActive = true
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var agency = new RescueAgency
        {
            UserId = user.Id,
            OrganizationName = req.OrganizationName.Trim(),
            RegistrationNumber = req.RegistrationNumber.Trim(),
            ContactPerson = req.ContactPerson.Trim(),
            Phone = req.Phone.Trim(),
            Email = email,
            Address = req.Address.Trim(),
            Latitude = req.Latitude,
            Longitude = req.Longitude,
            ServicesCsv = req.ServicesCsv.Trim(),
            DisasterTypesCsv = req.DisasterTypesCsv.Trim(),
            ResourcesSummary = req.ResourcesSummary.Trim(),
            TeamSize = Math.Max(1, req.TeamSize),
            VerificationStatus = VerificationStatus.Pending,
            AvailabilityStatus = AvailabilityStatus.Available
        };

        _db.RescueAgencies.Add(agency);
        await _db.SaveChangesAsync();

        var token = _tokenService.CreateToken(user);
        return CreatedAtAction(nameof(Login), new AuthResponse(
            token, user.Id, user.FullName, user.Email, user.Role.ToString(), agency.Id
        ));
    }
}

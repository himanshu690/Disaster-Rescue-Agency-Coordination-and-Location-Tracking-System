using DisasterResponse.Api.Models;
using DisasterResponse.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace DisasterResponse.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        await db.Database.EnsureCreatedAsync();

        // Ensure ExternalEventId column exists on pre-existing SQLite databases
        try
        {
            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE DisasterIncidents ADD COLUMN ExternalEventId TEXT;");
        }
        catch
        {
            // Column already exists
        }

        if (await db.Users.AnyAsync())
            return;

        var admin = new User
        {
            FullName = "System Administrator",
            Email = "admin@disasterresponse.gov",
            PasswordHash = TokenService.HashPassword("Admin@123"),
            Role = UserRole.Administrator,
            IsActive = true
        };

        var authority = new User
        {
            FullName = "Regional Emergency Commander",
            Email = "authority@disasterresponse.gov",
            PasswordHash = TokenService.HashPassword("Authority@123"),
            Role = UserRole.AuthorizedAuthority,
            IsActive = true
        };

        var agencyUsers = new[]
        {
            new User
            {
                FullName = "Metro Rapid Medical Director",
                Email = "medical@rescue.org",
                PasswordHash = TokenService.HashPassword("Agency@123"),
                Role = UserRole.RescueAgency,
                IsActive = true
            },
            new User
            {
                FullName = "Riverfront Flood & Boat Ops",
                Email = "flood@rescue.org",
                PasswordHash = TokenService.HashPassword("Agency@123"),
                Role = UserRole.RescueAgency,
                IsActive = true
            },
            new User
            {
                FullName = "Central Fire & Hazmat Command",
                Email = "fire@rescue.org",
                PasswordHash = TokenService.HashPassword("Agency@123"),
                Role = UserRole.RescueAgency,
                IsActive = true
            },
            new User
            {
                FullName = "Urban Search & Canine Unit",
                Email = "usar@rescue.org",
                PasswordHash = TokenService.HashPassword("Agency@123"),
                Role = UserRole.RescueAgency,
                IsActive = true
            },
            new User
            {
                FullName = "Highland Volunteer Relief Corps",
                Email = "pending@rescue.org",
                PasswordHash = TokenService.HashPassword("Agency@123"),
                Role = UserRole.RescueAgency,
                IsActive = true
            }
        };

        db.Users.Add(admin);
        db.Users.Add(authority);
        db.Users.AddRange(agencyUsers);
        await db.SaveChangesAsync();

        var agencies = new List<RescueAgency>
        {
            new()
            {
                UserId = agencyUsers[0].Id,
                OrganizationName = "Metro Rapid Medical & Trauma Unit",
                RegistrationNumber = "REG-MED-2041",
                ContactPerson = "Dr. Ananya Sharma",
                Phone = "+91-11-2345-8801",
                Email = agencyUsers[0].Email,
                Address = "Connaught Place Sector 4, New Delhi",
                Latitude = 28.6315,
                Longitude = 77.2167,
                ServicesCsv = "Medical,Trauma Care,Ambulance Dispatch,Triage",
                DisasterTypesCsv = "Earthquake,Fire,Flood,Building Collapse",
                ResourcesSummary = "6 ALS Ambulances, 24 Paramedics, Mobile Triage Tent",
                TeamSize = 28,
                VerificationStatus = VerificationStatus.Verified,
                AvailabilityStatus = AvailabilityStatus.Available,
                VerifiedAt = DateTime.UtcNow.AddDays(-12),
                VerifiedByUserId = admin.Id
            },
            new()
            {
                UserId = agencyUsers[1].Id,
                OrganizationName = "Yamuna Riverfront Flood Rescue",
                RegistrationNumber = "REG-FLD-1092",
                ContactPerson = "Capt. Vikram Nair",
                Phone = "+91-11-2345-8802",
                Email = agencyUsers[1].Email,
                Address = "ITO Barrage Marine Post, New Delhi",
                Latitude = 28.6289,
                Longitude = 77.2495,
                ServicesCsv = "Flood Relief,Water Rescue,Evacuation,Search & Rescue",
                DisasterTypesCsv = "Flood,Cyclone,Dam Breach",
                ResourcesSummary = "8 Inflatable Rescue Boats, 14 Divers, 200 Life Jackets",
                TeamSize = 22,
                VerificationStatus = VerificationStatus.Verified,
                AvailabilityStatus = AvailabilityStatus.Available,
                VerifiedAt = DateTime.UtcNow.AddDays(-9),
                VerifiedByUserId = admin.Id
            },
            new()
            {
                UserId = agencyUsers[2].Id,
                OrganizationName = "Central Fire & Hazmat Response",
                RegistrationNumber = "REG-FIR-3310",
                ContactPerson = "Chief Rajesh Verma",
                Phone = "+91-11-2345-8803",
                Email = agencyUsers[2].Email,
                Address = "Barakhamba Fire Station, New Delhi",
                Latitude = 28.6298,
                Longitude = 77.2241,
                ServicesCsv = "Firefighting,Hazmat Containment,Search & Rescue",
                DisasterTypesCsv = "Fire,Chemical Spill,Industrial Accident",
                ResourcesSummary = "4 Fire Tenders, 2 Hazmat Suits Squads, Thermal Drones",
                TeamSize = 35,
                VerificationStatus = VerificationStatus.Verified,
                AvailabilityStatus = AvailabilityStatus.BusyOnMission,
                VerifiedAt = DateTime.UtcNow.AddDays(-20),
                VerifiedByUserId = admin.Id
            },
            new()
            {
                UserId = agencyUsers[3].Id,
                OrganizationName = "National Urban Search & Rescue (USAR)",
                RegistrationNumber = "REG-USR-4418",
                ContactPerson = "Cmdr. Meera Kulkarni",
                Phone = "+91-11-2345-8804",
                Email = agencyUsers[3].Email,
                Address = "Dwarka Sector 10 Base, New Delhi",
                Latitude = 28.5823,
                Longitude = 77.0588,
                ServicesCsv = "Search & Rescue,Structural Shoring,Canine Detection,Medical",
                DisasterTypesCsv = "Earthquake,Building Collapse,Landslide",
                ResourcesSummary = "3 Heavy Rescue Trucks, 4 K9 Units, Acoustic Sensors",
                TeamSize = 40,
                VerificationStatus = VerificationStatus.Verified,
                AvailabilityStatus = AvailabilityStatus.Available,
                VerifiedAt = DateTime.UtcNow.AddDays(-5),
                VerifiedByUserId = admin.Id
            },
            new()
            {
                UserId = agencyUsers[4].Id,
                OrganizationName = "Highland Volunteer Relief Corps",
                RegistrationNumber = "REG-VOL-9901",
                ContactPerson = "Rohan Deshmukh",
                Phone = "+91-11-2345-8805",
                Email = agencyUsers[4].Email,
                Address = "Rohini Sector 7 Hub, New Delhi",
                Latitude = 28.7041,
                Longitude = 77.1025,
                ServicesCsv = "Shelter & Logistics,Food Distribution,First Aid",
                DisasterTypesCsv = "Flood,Earthquake,Cyclone",
                ResourcesSummary = "500 Emergency Kits, 2 Supply Vans, 15 Volunteers",
                TeamSize = 15,
                VerificationStatus = VerificationStatus.Pending,
                AvailabilityStatus = AvailabilityStatus.Available
            }
        };

        db.RescueAgencies.AddRange(agencies);
        await db.SaveChangesAsync();

        var incidents = new List<DisasterIncident>
        {
            new()
            {
                Title = "Flash Flooding at Yamuna Low-Lying Embankment",
                DisasterType = "Flood",
                Severity = IncidentSeverity.Critical,
                Status = IncidentStatus.Coordinating,
                Description = "Rapid water level rise stranded 45 residents near the eastern embankment. Boat evacuation and triage required.",
                Address = "Mayur Vihar Phase 1 Floodplain, New Delhi",
                Latitude = 28.6095,
                Longitude = 77.2890,
                ReportedByUserId = authority.Id,
                ReportedByName = authority.FullName,
                ReportedAt = DateTime.UtcNow.AddMinutes(-42)
            },
            new()
            {
                Title = "Warehouse Fire & Smoke Plume in Okhla Industrial Zone",
                DisasterType = "Fire",
                Severity = IncidentSeverity.High,
                Status = IncidentStatus.InProgress,
                Description = "Electrical short circuit triggered fire in packaging warehouse. Adjacent chemical drums at risk.",
                Address = "Okhla Industrial Area Phase II, New Delhi",
                Latitude = 28.5355,
                Longitude = 77.2732,
                ReportedByUserId = authority.Id,
                ReportedByName = authority.FullName,
                ReportedAt = DateTime.UtcNow.AddHours(-2)
            },
            new()
            {
                Title = "Partial Structural Collapse After Tremor",
                DisasterType = "Earthquake",
                Severity = IncidentSeverity.High,
                Status = IncidentStatus.Reported,
                Description = "Old commercial annex suffered partial facade collapse; 6 workers unaccounted for.",
                Address = "Karol Bagh Market Road, New Delhi",
                Latitude = 28.6519,
                Longitude = 77.1909,
                ReportedByUserId = authority.Id,
                ReportedByName = authority.FullName,
                ReportedAt = DateTime.UtcNow.AddMinutes(-18)
            }
        };

        db.DisasterIncidents.AddRange(incidents);
        await db.SaveChangesAsync();

        var fireDist = GeoService.CalculateDistanceKm(
            incidents[1].Latitude, incidents[1].Longitude,
            agencies[2].Latitude, agencies[2].Longitude);

        db.IncidentCoordinations.Add(new IncidentCoordination
        {
            IncidentId = incidents[1].Id,
            AgencyId = agencies[2].Id,
            CoordinatedByUserId = authority.Id,
            CoordinatedByName = authority.FullName,
            Status = CoordinationStatus.OnSite,
            Notes = "Fire tenders deployed to contain eastern perimeter.",
            DistanceKm = fireDist,
            CreatedAt = DateTime.UtcNow.AddHours(-1.5),
            UpdatedAt = DateTime.UtcNow.AddMinutes(-30)
        });

        await db.SaveChangesAsync();
    }
}

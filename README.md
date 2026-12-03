# Disaster Rescue Agency Coordination and Location Tracking System

A centralized **.NET 10 / ASP.NET Core** platform for disaster incident reporting, agency verification, live availability tracking, and OpenStreetMap-based proximity search & coordination.

## Project Structure
- `DisasterResponse.Api/` — ASP.NET Core Web API, EF Core + SQLite, JWT RBAC authentication, Haversine distance search, and interactive Leaflet/OpenStreetMap web UI (`wwwroot/`).
- `DisasterResponse.Tests/` — xUnit unit and integration tests using `WebApplicationFactory<Program>`.

## Running the Application
```powershell
dotnet run --project DisasterResponse.Api
```
Then open the URL printed in the console (for example `http://localhost:5xxx`).

## Running Tests
```powershell
dotnet test
```

## Demo Accounts (Seeded Automatically)
| Role | Email | Password |
| :--- | :--- | :--- |
| **Administrator** | `admin@disasterresponse.gov` | `Admin@123` |
| **Authorized Authority** | `authority@disasterresponse.gov` | `Authority@123` |
| **Rescue Agency (Medical)** | `medical@rescue.org` | `Agency@123` |
| **Rescue Agency (Flood)** | `flood@rescue.org` | `Agency@123` |
| **Rescue Agency (Pending)** | `pending@rescue.org` | `Agency@123` |

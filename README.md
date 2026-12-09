# Disaster Rescue Agency Coordination and Location Tracking System

A full-stack disaster response platform built with **.NET 10, ASP.NET Core, MongoDB (Atlas-ready), React, Vite, and Leaflet/OpenStreetMap**.

The repository is split into two independent folders (`frontend/` and `backend/`) so you can develop and deploy each side separately.

## Project Structure

| Path | Purpose |
| :--- | :--- |
| `frontend/` | React + Vite web application (`dist/` build output) |
| `backend/DisasterResponse.Api/` | ASP.NET Core Web API, JWT authentication, and MongoDB data layer |
| `backend/DisasterResponse.Tests/` | xUnit integration and unit tests |
| `backend/DisasterResponse.slnx` | .NET solution file |
| `backend/Dockerfile` | Container build for deploying the backend API |

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Node.js](https://nodejs.org/) 18 or newer
- A [MongoDB Atlas](https://www.mongodb.com/atlas) cluster (or local MongoDB instance)

## Configure MongoDB Atlas

1. In MongoDB Atlas, create a cluster and database user, and allow network access (for cloud deployments, allow `0.0.0.0/0` or your host's outbound IPs).
2. Copy your Atlas connection string:
   ```text
   mongodb+srv://<username>:<password>@<cluster>.mongodb.net/?retryWrites=true&w=majority
   ```
3. Configure it in `backend/DisasterResponse.Api/appsettings.Development.json` (for local dev) or via environment variables (recommended for production):
   - `MongoDb__ConnectionString` (or `MONGODB_URI`)
   - `MongoDb__DatabaseName` (or `MONGODB_DATABASE`, defaults to `disaster_response`)

## Run Locally

### 1. Start the Backend (`backend/`)

```powershell
$env:MongoDb__ConnectionString = "mongodb+srv://<user>:<password>@<cluster>.mongodb.net/?retryWrites=true&w=majority"
dotnet run --project backend/DisasterResponse.Api
```

- API URL: `http://localhost:5144`
- Health check: `http://localhost:5144/health`
- OpenAPI (Development): `http://localhost:5144/openapi/v1.json`

On first startup against an empty database, `DbSeeder` automatically creates indexes and seeds sample users, agencies, and incidents.

### 2. Start the Frontend (`frontend/`)

```powershell
cd frontend
npm install
npm run dev
```

Open `http://localhost:5173`. Vite proxies `/api` requests to `http://localhost:5144`.

> **Windows path note:** If your local folder path contains `#` (e.g. `c# project`), Vite's Rollup bundler may fail to resolve `/src/main.jsx` locally. Renaming the parent folder to remove `#` resolves this.

## Running Tests

```powershell
dotnet test backend/DisasterResponse.slnx
```

## Demo Accounts

Accounts are seeded automatically when the `users` collection is empty.

| Role | Organization / Purpose | Email | Password |
| :--- | :--- | :--- | :--- |
| Administrator | System administrator | `admin@disasterresponse.gov` | `Admin@123` |
| Authorized Authority | Regional emergency command | `authority@disasterresponse.gov` | `Authority@123` |
| Rescue Agency (Verified) | Metro Rapid Medical & Trauma Unit | `medical@rescue.org` | `Agency@123` |
| Rescue Agency (Verified) | Yamuna Riverfront Flood Rescue | `flood@rescue.org` | `Agency@123` |
| Rescue Agency (Verified) | Central Fire & Hazmat Response | `fire@rescue.org` | `Agency@123` |
| Rescue Agency (Verified) | National Urban Search & Rescue | `usar@rescue.org` | `Agency@123` |
| Rescue Agency (Pending) | Highland Volunteer Relief Corps | `pending@rescue.org` | `Agency@123` |

## Deployment

### Deploy `backend/` (Render, Railway, Fly.io, Azure Container Apps)

Use `backend/Dockerfile` with `backend/` as the root/context directory, and set these environment variables:

- `ASPNETCORE_ENVIRONMENT=Production`
- `MONGODB_URI=mongodb+srv://<user>:<password>@<cluster>.mongodb.net/?retryWrites=true&w=majority`
- `MONGODB_DATABASE=disaster_response`
- `CORS_ALLOWED_ORIGINS=https://your-frontend-domain.vercel.app`
- `Jwt__Secret=<a-long-random-secret-at-least-32-bytes>`
- `Jwt__Issuer=DisasterResponse.Api`
- `Jwt__Audience=DisasterResponse.Client`

### Deploy `frontend/` (Vercel, Netlify, Cloudflare Pages)

Set `frontend/` as the root directory:

- **Build command:** `npm run build`
- **Output directory:** `dist`
- **Environment variable:** `VITE_API_BASE_URL=https://your-backend-api-url`

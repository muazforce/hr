# SociHR

SociHR tracks staff engagement (likes, comments, shares) on company social media posts. Admins create monitoring sessions, tick each staff member's engagement, and export the results as PDF and Excel reports.

## Stack

| Part | Technology |
| --- | --- |
| Frontend | React 19, TypeScript, Vite, TanStack Query, ECharts |
| Backend | ASP.NET Core 8 Web API, Entity Framework Core, PostgreSQL (Supabase) |
| Reports | QuestPDF (PDF), ClosedXML (Excel) |
| Auth | JWT with optional TOTP two-factor login |
| Hosting | Docker on Render, kept awake by a cron-job.org job that calls `/health` |

## Documentation

In Bahasa Melayu:

- [Architecture](docs/ARCHITECTURE.md)
- [Database](docs/DATABASE.md)
- [API reference](docs/API.md)
- [Operations](docs/OPERATIONS.md): deploy, rollback, backup, troubleshooting
- [Handover](docs/HANDOVER.md): checklist and known issues

## Repository layout

```
socihr-frontend/          React single-page app
  src/pages/              One file per route
  src/components/         Shared UI components
  src/services/api/       API client, split by domain (staff, sessions, reports, ...)
  src/contexts/           Auth, theme and date-filter React contexts
  src/lib/                Query client, query keys, route prefetching
socihr-backend/           ASP.NET Core API (also serves the built frontend from wwwroot)
  Controllers/            HTTP endpoints; all share AppControllerBase
  Contracts/              Request and response types used by the controllers
  Reports/                PDF and Excel generation, plus the queries behind them
  Models/                 EF Core entities
  Data/                   DbContext, seed data, and SQL scripts in Data/Scripts
  Helpers/                Ranking, tick calculation, audit log, logo processing
  Validators/             FluentValidation rules
  Startup/                Service registration, middleware, database preparation
socihr-backend.Tests/     xUnit tests for the backend
tests/                    Playwright end-to-end tests
nginx/, docker-compose.yml  Optional gateway with two API replicas
Dockerfile                Production image (builds frontend, then backend)
```

## Running locally

Requirements: Node 20+, .NET 8 SDK, and a PostgreSQL database.

1. Backend configuration: copy `socihr-backend/appsettings.Development.example.json` to `socihr-backend/appsettings.Development.json` and fill in the connection string and a JWT key. This file is git-ignored.
2. Start the API (http://localhost:5094):

   ```
   cd socihr-backend
   dotnet run
   ```

   The API cannot build an empty database: restore a backup first (see [docs/OPERATIONS.md](docs/OPERATIONS.md)). On start it only adds a few missing tables and columns. Set `ADMIN_PASSWORD` to create the initial `admin` user.
3. Start the frontend (http://localhost:5173):

   ```
   cd socihr-frontend
   npm install
   npm run dev
   ```

   The frontend calls `VITE_API_BASE_URL`, which defaults to `http://localhost:5094/api`.

## Environment variables (production)

| Name | Purpose |
| --- | --- |
| `ConnectionStrings__DefaultConnection` | PostgreSQL connection string or `postgres://` URI |
| `JWT__Key` | JWT signing key (required) |
| `Jwt__Issuer`, `Jwt__Audience` | Token issuer and audience (`socihr-backend` / `socihr-frontend`) |
| `ADMIN_PASSWORD` | Creates the `admin` user if it does not exist |
| `SOCIHR_BEHIND_PROXY` | Set to `true` when running behind the nginx gateway |

## Tests

```
cd socihr-backend.Tests && dotnet test
npm install && npx playwright test
```

## Deployment

Render builds the root `Dockerfile`: it builds the frontend, publishes the backend, and copies the frontend build into `wwwroot`.

The free Render plan sleeps after a period without traffic. A cron-job.org job calls `GET /health` on a schedule to keep it awake. When the service URL changes, update that job.

## Roles

- **SuperAdmin**: full access, including user management.
- **DeptAdmin**: limited to staff, engagement, dashboards and reports of their own department. The API enforces this; see [docs/API.md](docs/API.md).

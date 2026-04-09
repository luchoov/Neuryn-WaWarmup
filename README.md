# Neuryn WaWarmup

Warmup platform for WhatsApp instances with a .NET 10 API, a Next.js operations panel, scheduled jobs, realtime updates over SignalR, and external adapters for Evolution API and Gemini.

## Stack

- Backend: ASP.NET Core 10, EF Core 10, PostgreSQL, Redis, Hangfire, SignalR, Refit, JWT
- Frontend: Next.js 16, React 19, TypeScript, Tailwind CSS v4, React Query, Zustand
- Local infra: Docker Compose

## Scope

- Admin login with JWT
- CRUD for instances, profiles, and public entities
- Persistent orchestrator configuration
- Dashboard with real session metrics
- Logs and instance detail views
- SignalR events for instance status, sessions, logs, and daily stats
- `FlowA` enabled for automatic scheduling
- `FlowB` implemented but not automatically scheduled
- `FlowC` intentionally deferred

## Repository layout

```text
backend/
  src/
    WarmupPlatform.Api/
    WarmupPlatform.InstanceManager/
    WarmupPlatform.ProfileManager/
    WarmupPlatform.Orchestrator/
    WarmupPlatform.DialogEngine/
    WarmupPlatform.BehaviorSimulator/
    WarmupPlatform.FlowExecutors/
    WarmupPlatform.EvolutionAdapter/
    WarmupPlatform.Shared/
frontend/
docker-compose.yml
.env.example
```

## Environment files

Root:

- Copy `.env.example` to `.env` before running Docker Compose.
- This file drives container ports, database credentials, admin seed values, and external integration settings.

Frontend local dev:

- Copy `frontend/.env.example` to `frontend/.env.local` when running `pnpm dev`.

Update these values before any non-local deployment:

- `JWT_SECRET`
- `ADMIN_PASSWORD`
- `POSTGRES_PASSWORD`
- `EVOLUTION_API_BASE_URL`
- `EVOLUTION_API_KEY`
- `GEMINI_API_KEY`
- `NEXT_PUBLIC_API_URL`
- `NEXT_PUBLIC_SIGNALR_URL`

In `Development`, the API falls back to controlled Evolution and Gemini stubs when credentials are missing. Outside `Development`, the app fails fast if required configuration is missing.

## Quick start

```powershell
Copy-Item .env.example .env
docker compose up -d --build
```

Default endpoints:

- Frontend: [http://localhost:3000](http://localhost:3000)
- API: [http://localhost:5000](http://localhost:5000)
- Hangfire: [http://localhost:5000/hangfire](http://localhost:5000/hangfire)
- PostgreSQL: `localhost:5432`
- Redis: `localhost:6379`

Default admin credentials:

- Username: `admin`
- Password: `WarmupAdmin123!`

## Local development

Start infrastructure only:

```powershell
docker compose up -d postgres redis
```

Apply migrations:

```powershell
dotnet ef database update --project .\\backend\\src\\WarmupPlatform.Api\\WarmupPlatform.Api.csproj --startup-project .\\backend\\src\\WarmupPlatform.Api\\WarmupPlatform.Api.csproj
```

Run the backend:

```powershell
dotnet build .\\backend\\WarmupPlatform.slnx
dotnet run --project .\\backend\\src\\WarmupPlatform.Api\\WarmupPlatform.Api.csproj
```

Run the frontend:

```powershell
Copy-Item .\\frontend\\.env.example .\\frontend\\.env.local
Set-Location .\\frontend
pnpm install
pnpm dev
```

## Validation

```powershell
dotnet build .\\backend\\WarmupPlatform.slnx
Set-Location .\\frontend
pnpm build
```

## Operational notes

- Development seeding creates the initial admin user, base orchestrator config, example profiles, and example public entities.
- Hangfire Dashboard is protected with JWT authentication.
- The API is exposed under `/api/v1`.
- The frontend uses `NEXT_PUBLIC_API_URL` and `NEXT_PUBLIC_SIGNALR_URL`.
- The functional reference for this iteration is [codex-prompt-warmup-platform-updated.md](./codex-prompt-warmup-platform-updated.md).

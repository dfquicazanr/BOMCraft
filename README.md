# BOMCraft

Manufacturing cost and BOM management platform for makers and small manufacturers.

## Stack

- **Frontend:** React 18, Vite, TypeScript, Tailwind CSS, TanStack Query
- **Backend:** ASP.NET Core 8, Identity + JWT, EF Core, PostgreSQL
- **Auth:** Local registration/login, JWT access tokens, server-side refresh tokens

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- [Node.js 20+](https://nodejs.org/)
- [Docker](https://www.docker.com/) (for PostgreSQL)

## Quick start

### 1. Start PostgreSQL

```bash
docker compose up -d
```

### 2. Run the API

```bash
cd apps/api
dotnet run
```

API: http://localhost:5000 — Swagger: http://localhost:5000/swagger

Migrations run automatically on startup when the database is reachable.

### 3. Run the web app

```bash
cd apps/web
npm install
npm run dev
```

App: http://localhost:5173 (proxies `/api` to the backend)

## Configuration

| Setting | Location | Notes |
|---------|----------|-------|
| Database | `apps/api/appsettings.json` | Default: `localhost:5432`, user/pass `bomcraft` |
| JWT signing key | `apps/api/appsettings.Development.json` | Change in production |
| CORS origins | `apps/api/appsettings.json` | Default includes `http://localhost:5173` |

Password reset links are logged to the API console in development (see `ConsoleEmailSender`).

## Tests

```bash
export DOTNET_ROOT="$HOME/.dotnet"
export PATH="$DOTNET_ROOT:$DOTNET_ROOT/tools:$PATH"
dotnet test
```

Tests use an in-memory database; PostgreSQL is not required for `dotnet test`.

## Project structure

```
apps/
  api/          ASP.NET Core Web API
  api.tests/    Integration tests
  web/          Vite React SPA
docker-compose.yml
VISION.MD       Product vision
docs/
  INFRASTRUCTURE.md   Architecture, API, cost engine, FastAPI rewrite plan
```

> **Note:** The backend is planned to be rewritten in **FastAPI**. See [docs/INFRASTRUCTURE.md](docs/INFRASTRUCTURE.md) for the full system architecture and migration guide.

## Features (v1)

- Multi-tenant workspaces with RBAC (Admin, Manager, Editor, Viewer)
- Components and supplier listings with effective unit cost
- Products, variants, nested BOMs, and subassemblies
- Production configurations with line overrides and comparison
- Manufacturing costs: labor, print/electricity, consumables, waste margins
- Cost breakdown per variant + configuration

# BOMCraft — Infrastructure & Architecture

This document describes how the current system works end-to-end: runtime topology, domain model, API surface, auth/tenancy, and the cost engine. It is written as a reference for rewriting the backend in **FastAPI** while keeping the React frontend and PostgreSQL schema largely compatible.

---

## Runtime topology (local dev)

```
┌─────────────────┐     /api/* proxy      ┌──────────────────────┐
│  React SPA      │ ────────────────────► │  ASP.NET Core 8 API  │
│  Vite :5173     │                       │  Kestrel :5000       │
└─────────────────┘                       └──────────┬───────────┘
                                                     │ Npgsql
                                                     ▼
                                          ┌──────────────────────┐
                                          │  PostgreSQL 16       │
                                          │  Docker :5432        │
                                          │  db/user: bomcraft    │
                                          └──────────────────────┘
```

| Process | Command | Port |
|---------|---------|------|
| Database | `docker compose up -d` (or `docker.exe compose up -d` on WSL) | 5432 |
| API | `npm run dev:api` or `dotnet run --project apps/api` | 5000 |
| Web | `npm run dev:web` | 5173 |

The Vite dev server proxies all `/api` requests to `http://localhost:5000` (`apps/web/vite.config.ts`). In production you would serve the built SPA statically and reverse-proxy `/api` to the backend.

**External dependency:** `CurrencyConversionService` calls `https://open.er-api.com/v6/latest/USD` for live FX rates, with a configurable USD→COP fallback in `appsettings.json`.

---

## Repository layout

```
BOMCraft/
├── apps/
│   ├── api/                 # ASP.NET Core 8 Web API (to be replaced by FastAPI)
│   │   ├── Controllers/     # HTTP endpoints
│   │   ├── Services/        # Business logic (cost engine, auth, FX)
│   │   ├── Models/          # EF Core entities
│   │   ├── Data/            # DbContext + EF migrations
│   │   ├── Authorization/   # Workspace RBAC policies
│   │   └── Middleware/      # Workspace context from JWT
│   ├── api.tests/           # Integration tests (in-memory DB)
│   └── web/                 # React 18 + Vite + TanStack Query + Tailwind
├── docker-compose.yml       # PostgreSQL only (no app containers yet)
├── BOMCraft.sln
├── VISION.MD                # Product vision
└── docs/
```

There is **no production deployment** configuration yet — only local Docker for Postgres and manual `dotnet run` / `npm run dev`.

---

## Multi-tenancy & auth

### Workspace model

Every business entity implements `IWorkspaceEntity` and carries a `WorkspaceId`. EF Core applies a **global query filter** so authenticated requests only see rows for the active workspace (`AppDbContext`).

| Concept | Table / model | Notes |
|---------|---------------|-------|
| Workspace | `Workspaces` | Currency, electricity rate, default labor rate |
| Membership | `WorkspaceMembers` | User ↔ workspace with role |
| User | `AspNetUsers` | ASP.NET Identity |

### Roles (ascending privilege)

`Viewer` → `Editor` → `Manager` → `Admin`

Policies on controllers use `[Authorize(Policy = "Viewer|Editor|Manager|Admin")]`.

### JWT flow

1. **Register / Login** → access token (15 min) + refresh token (7 days, hashed in DB).
2. Access token claims: `sub` (user id), `workspace_id`, `role`.
3. `WorkspaceMiddleware` reads claims into `IWorkspaceContext` per request.
4. **Refresh** (`POST /api/auth/refresh`) issues new tokens; old refresh token is rotated.
5. Frontend stores auth in `localStorage` (`bomcraft_auth`); axios interceptor attaches `Authorization: Bearer` and auto-refreshes on 401.

### Password rules

Min 8 chars, upper, lower, digit, symbol. Reset tokens logged to console in dev (`ConsoleEmailSender`).

---

## Domain model (PostgreSQL)

### Part catalog

| Entity | Purpose |
|--------|---------|
| `PurchasedPart` | Off-the-shelf items (hardware, strings, cases) |
| `PurchasedPartListing` | Supplier quote: price, shipping, currency, default flag |
| `PurchasedPartListingPriceTier` | Volume pricing (min qty → unit price) |
| `ManufacturedPart` | In-house fabricated items (3D prints, CNC) |
| `ManufacturedPartMaterialUsage` | Material recipe per manufactured part |
| `ManufacturedPartMachineUsage` | Machine time recipe per manufactured part |
| `Material` | Raw stock (filament, resin) |
| `MaterialListing` | Supplier pricing for materials |
| `Subassembly` | Reusable BOM subtree |

Legacy `Component` entities were removed; BOM lines reference typed parts only.

### Products & BOM

| Entity | Purpose |
|--------|---------|
| `Product` | Top-level sellable item |
| `ProductVariant` | SKU/version (Essential Bare, Signature Bundle, …) |
| `BomNode` | Tree node; owner = `Product`, `Variant`, or `Subassembly` |

**BOM line types** (`BomLineType`): `PurchasedPart`, `ManufacturedPart`, `Subassembly`.

Product BOM lines are inherited by all variants. Variant BOM adds deltas only.

### Production configurations

| Entity | Purpose |
|--------|---------|
| `ProductionConfiguration` | Named scenario per variant (wholesale batch, overrides) |
| `ConfigurationLine` | Per-BOM-node include/exclude or quantity override |

**Retail cost** does not require a saved configuration — the cost engine synthesizes an in-memory `"Retail"` config with no override lines.

Configurations have `SortOrder` (reorderable in UI) and `BuildQuantity` (default batch size for tier selection).

### Manufacturing (per variant)

| Entity | Scope |
|--------|-------|
| `LaborStep` | Assembly time per variant |
| `ConsumableRule` | Glue, sandpaper, etc. |
| `WasteMargin` | Percent buffer on material/print |
| `MachineProfile` | Printer/machine power and optional hourly rate |
| `MaterialUsage` / `PrintJobCost` | Attached to BOM nodes or manufactured-part recipes |

---

## Cost engine

**Location:** `apps/api/Services/CostEngineService.cs`

This is the core business logic to port carefully to FastAPI/Python.

### Entry points

| Endpoint | Behavior |
|----------|----------|
| `GET /api/cost/variants/{id}` | Retail breakdown (no DB config) |
| `GET /api/cost/variants/{id}/configurations/{configId}` | Scenario breakdown |
| `GET /api/cost/products/{id}/matrix` | All variants × qty range (retail) |
| `POST /api/configurations/compare` | Side-by-side scenario comparison |

### Calculation pipeline (`BuildBreakdownAsync`)

1. Resolve **build quantity** (override or config default).
2. Load **product BOM + variant BOM** trees; apply configuration line overrides (skip included=false, scale quantities).
3. For each line:
   - **PurchasedPart** → default listing effective unit cost; pick price tier by `buildQty × bomQty`; convert currency.
   - **ManufacturedPart** → sum material usages (policy: proportional vs full pack) + machine usages from part recipe + optional BOM-node print/material.
   - **Subassembly** → recurse into subassembly BOM.
4. Add **variant manufacturing**: labor (minutes × hourly rate), consumables, waste margins.
5. Convert totals to quote currency (workspace default or `?currency=` param).
6. Return breakdown: material / labor / print / consumables / waste + line items.

### Volume tiers

`ListingPriceTierResolver` selects the best tier where `minOrderQuantity <= totalUnitsNeeded`.

### FX

`CurrencyConversionService` normalizes codes (USD, COP), caches rates ~1h, falls back to `Currency:UsdToCopFallback`.

---

## HTTP API surface

All routes are under `/api`. Auth routes are anonymous; everything else requires JWT + workspace policy.

| Prefix | Controller | Main resources |
|--------|------------|----------------|
| `/auth` | AuthController | register, login, refresh, logout, password reset |
| `/workspaces` | WorkspacesController | current workspace, settings, members, switch |
| `/purchased-parts` | PurchasedPartsController | parts + listings + price tiers |
| `/manufactured-parts` | ManufacturedPartsController | parts + material/machine recipes |
| `/materials` | MaterialsController | materials + listings |
| `/products` | ProductsController | products + variants |
| `/subassemblies` | SubassembliesController | subassemblies |
| `/bom` | BomController | CRUD for BOM trees by owner |
| `/configurations` | ConfigurationsController | scenarios, overrides, compare, reorder |
| `/manufacturing` | ManufacturingController | machines, labor, consumables, waste, BOM node print/material |
| `/cost` | CostController | retail, scenario, matrix |

Swagger UI: `http://localhost:5000/swagger`

---

## Frontend architecture

| Layer | Tech | Notes |
|-------|------|-------|
| Routing | React Router | Protected routes via `AuthContext` |
| Server state | TanStack Query | Per-entity query keys, cache invalidation on mutations |
| HTTP | Axios | Base `/api`, JWT interceptors in `lib/api.ts` |
| UI | Tailwind CSS 4 | Dark theme, amber accents |

Key pages: catalog CRUD, product detail (retail overview, variant accordions with BOM + scenarios), cost matrix CSV export, configuration override editor.

Types in `apps/web/src/lib/types.ts` mirror API DTOs — keep these aligned during FastAPI rewrite (or generate from OpenAPI).

---

## Database migrations

EF Core migrations live in `apps/api/Data/Migrations/`. They run **automatically on API startup** when Postgres is reachable (`Program.cs`).

Local EF tool manifest: `.config/dotnet-tools.json` (`dotnet-ef` 8.0.11).

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project apps/api
dotnet ef database update --project apps/api
```

---

## Tests

`apps/api.tests/` uses `WebApplicationFactory` with an **in-memory EF provider** (no Postgres required).

```bash
dotnet test apps/api.tests/BOMCraft.Api.Tests.csproj
```

Coverage includes auth, workspace isolation, material costing policies, price tiers, and route discovery.

---

## Configuration reference

| Key | File | Purpose |
|-----|------|---------|
| `ConnectionStrings:DefaultConnection` | `appsettings.json` | PostgreSQL |
| `Jwt:*` | `appsettings.json` + `appsettings.Development.json` (gitignored) | Signing key, token lifetimes |
| `Cors:Origins` | `appsettings.json` | Allowed frontend origins |
| `Frontend:BaseUrl` | `appsettings.json` | Password reset links |
| `Currency:UsdToCopFallback` | `appsettings.json` | FX fallback when API unavailable |

---

## FastAPI rewrite — recommended plan

### Keep as-is (initially)

- **PostgreSQL schema** — reuse existing tables; Alembic can baseline from current EF migrations or pg_dump.
- **React frontend** — same `/api` contract; update only if DTO shapes change.
- **Docker Compose** — Postgres service unchanged.

### Replace

| .NET component | FastAPI equivalent |
|----------------|-------------------|
| Controllers | FastAPI routers (`/api/...`) |
| EF Core + migrations | SQLAlchemy 2.0 + Alembic |
| ASP.NET Identity | Custom users table or `fastapi-users`; bcrypt password hashing |
| JWT (`TokenService`) | `python-jose` or `PyJWT` |
| `WorkspaceMiddleware` | FastAPI dependency injecting workspace context from JWT |
| Global query filters | SQLAlchemy `with_loader_criteria` or explicit `WHERE workspace_id =` in repos |
| `CostEngineService` | Python module — port algorithm line-by-line; add parity tests against .NET output |
| `FluentValidation` | Pydantic v2 models |
| Rate limiting | `slowapi` |
| Swagger | Built-in OpenAPI from FastAPI |

### Suggested project structure

```
apps/
  api-py/
    app/
      main.py
      routers/
      services/cost_engine.py
      models/          # SQLAlchemy
      schemas/         # Pydantic
      auth/
      db/
    alembic/
    tests/
  web/                 # unchanged
```

### Migration strategy

1. **Phase 1 — Parity:** Implement auth + workspace + one read-only endpoint; run both APIs against same DB for diff testing.
2. **Phase 2 — Cost engine:** Port `CostEngineService` with golden-file tests from existing `MaterialCostingTests` scenarios.
3. **Phase 3 — CRUD:** Port catalog and BOM controllers; point frontend proxy to FastAPI.
4. **Phase 4 — Decommission:** Remove `apps/api` (.NET) once test parity and manual QA pass.

### Critical invariants to preserve

- Workspace isolation on every query.
- JWT claims: `sub`, `workspace_id`, `role`.
- Retail cost = product BOM + variant BOM + manufacturing, no config required.
- Configuration overrides apply per scenario only.
- Price tier selection uses `buildQuantity × bomLineQuantity`.
- Multi-currency conversion path and fallback behavior.

---

## Known gaps / future infra

- No CI/CD pipeline
- No containerized API or web images
- No staging/production environment definitions
- Email is console-only in development
- `appsettings.Development.json` is gitignored (copy from team or create locally with a strong JWT key)

See also `VISION.MD` for product direction and `docs/SPLIT_DOMAIN_ROLLOUT.md` for the completed parts-domain migration checklist.

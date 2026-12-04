# Proveedores — Markovations Provider Portal

Provider portal (v1) for the Markovations HR SaaS platform. Markovations staff register provider companies and create their access; providers sign in to keep their company, contact and bank details up to date and upload the documents Markovations reviews.

The UI is bilingual (Spanish by default, English).

## Architecture

```
            ┌──────────────┐
 Browser ──▶│  Vue 3 portal │  (nginx in containers, Vite in dev)
            └──────┬───────┘
                   │ /api/*
            ┌──────▼───────┐
            │   Gateway    │  YARP reverse proxy
            └──┬────┬────┬─┘
     /api/identity  │    /api/documents
               │   /api/providers  │
        ┌──────▼─┐ ┌▼────────┐ ┌───▼───────┐
        │Identity│ │Providers│ │ Documents │──▶ Azure Blob Storage
        └───┬────┘ └───┬─────┘ └────┬──────┘
            └──────────┼────────────┘
                 SQL Server (one DB, one schema per service)
```

| Component | Path | Responsibility |
|---|---|---|
| **Identity.Api** | `src/Services/Identity` | Users, login, JWT issuing, password changes, lockout. Super users create provider accounts here. |
| **Providers.Api** | `src/Services/Providers` | Provider companies: legal data, contact, bank details, status. |
| **Documents.Api** | `src/Services/Documents` | Document upload/download (Azure Blob), review workflow. |
| **Gateway.Api** | `src/Gateway` | Single entry point; routes `/api/{service}/**`. |
| **BuildingBlocks** | `src/BuildingBlocks` | Shared JWT validation, roles/claims, DB setup, service defaults. |
| **Portal** | `web/portal` | Vue 3 + TypeScript + Pinia + vue-router + vue-i18n. |

### v1 decisions

- **.NET 10 (LTS)** minimal APIs, one deployable per service.
- **SQL Server, shared database**, but each service owns a schema (`identity`, `providers`, `documents`) and its own migrations history table. A service can move to its own database later by changing only its connection string.
- **JWT (HS256)** issued by Identity and validated by every service with a shared signing key. Planned: replace with a dedicated identity provider (e.g. Entra External ID) without changing the services' authorization code.
- **Azure Blob Storage** with a private container; files are only served through Documents.Api, which checks provider access.
- Services talk to each other only through the frontend for now (no service-to-service calls), so they stay independent.

### Roles

| Role | Who | Can |
|---|---|---|
| `SuperUser` | Markovations staff | Create providers and their user accounts, edit company identity, change provider status, reset passwords, deactivate users, review documents. |
| `ProviderUser` | A provider's employee | See and edit their own company's contact/bank details, upload and manage their own documents. |

Provider accounts are **only** created by a super user. The super user gets a one-time temporary password to hand over; the provider must change it at first sign-in.

### Security notes

- Passwords hashed with ASP.NET Core Identity's PBKDF2 hasher; policy: 10+ chars, upper, lower, digit.
- Per-account lockout (5 failures → 15 min) plus per-IP rate limit on login (10/min).
- Provider data isolation is enforced server-side on every endpoint (`CanAccessProvider`), not just in the UI.
- Uploads: PDF/PNG/JPEG only, 10 MB max, checked by file signature (not just extension).
- Internal notes on providers are never returned to provider users.

## Running locally

### Option A: Docker Compose (everything)

```bash
cp .env.example .env
docker compose up --build
```

- Portal: http://localhost:8080
- Gateway: http://localhost:5000
- Sign in with `SUPERUSER_EMAIL` / `SUPERUSER_PASSWORD` from `.env`; you'll be asked to change the password.

### Option B: services on your machine (for development)

Requirements: .NET SDK 10, Node 22+, and SQL Server + Azurite (the compose file can run just those):

```bash
docker compose up -d sqlserver azurite
# Create the database once:
docker compose run --rm db-init

# In four terminals (or your IDE's compound launch):
dotnet run --project src/Services/Identity/Identity.Api     # :5101
dotnet run --project src/Services/Providers/Providers.Api   # :5102
dotnet run --project src/Services/Documents/Documents.Api   # :5103
dotnet run --project src/Gateway/Gateway.Api                # :5000

# Portal (proxies /api to the gateway)
cd web/portal && npm install && npm run dev                 # http://localhost:5173
```

In Development, migrations run on startup and a super user is seeded: `admin@markovations.local` / `ChangeMe-Dev-2026` (see `appsettings.Development.json`).

### Tests

```bash
dotnet test Proveedores.slnx
cd web/portal && npm run build   # includes the TypeScript type check
```

## Configuration

| Setting | Services | Notes |
|---|---|---|
| `ConnectionStrings:PortalDb` | Identity, Providers, Documents | Same database for all three. |
| `Jwt:SigningKey` | Identity, Providers, Documents | ≥ 32 chars, identical in all services. **Key Vault in Azure.** |
| `Jwt:Issuer`, `Jwt:Audience`, `Jwt:AccessTokenMinutes` | same | Defaults in `appsettings.json`. |
| `Database:MigrateOnStartup` | same | `true` locally; in Azure prefer running migrations in the release pipeline. |
| `Seed:SuperUser:Email/Password` | Identity | Creates the first super user if none exists. |
| `BlobStorage:ConnectionString`, `BlobStorage:ContainerName` | Documents | Azurite locally. |
| `ReverseProxy:Clusters:*` | Gateway | Service addresses. |
| `Cors:AllowedOrigins` | Gateway | Only needed if the portal is on another origin. |

Environment variables use `__` as separator, e.g. `Jwt__SigningKey`.

### Database migrations

Each service has its own EF Core migrations in `Data/Migrations`:

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/Services/Providers/Providers.Api --output-dir Data/Migrations
```

## Deploying to Azure (suggested)

- **Azure Container Apps**: one app per service (internal ingress) + gateway (external ingress); portal as a container or **Azure Static Web Apps**.
- **Azure SQL Database** for `PortalDb`, **Azure Storage** account for documents.
- **Key Vault** for `Jwt:SigningKey`, connection strings and the seed password; use managed identities where possible.
- **Application Insights** for logs and traces (not wired yet).

## Project layout

```
src/
  BuildingBlocks/Markovations.Proveedores.BuildingBlocks/   shared auth, data, hosting
  Services/Identity/Identity.Api/
  Services/Providers/Providers.Api/
  Services/Documents/Documents.Api/
  Gateway/Gateway.Api/
  Dockerfile                                                shared service image
tests/Portal.UnitTests/
web/portal/                                                 Vue 3 app
docker-compose.yml
```

## Not in v1 yet

- Email notifications (new account credentials, document reviewed, documents about to expire).
- AI agents with Claude (e.g. checking uploaded documents against the provider's data).
- Refresh tokens and the dedicated identity service.
- Audit log of changes.
- Markovations' official logo and color palette (placeholders in `web/portal/src/assets/main.css`).

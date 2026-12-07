# Viperball Data Services

A standalone Microsoft-stack administration sidecar for [quarterback/viperball](https://github.com/quarterback/viperball). It ingests real Viperball game exports, validates and reconciles them, manages exceptions and certification, preserves audit history, and serves rules-committee research.

The Python engine remains the simulation system. This repository does not import, rewrite, or reimplement it.

## What works now

- JSON ingestion through Blazor or `POST /api/ingestion/games`.
- Normalized SQL Server records for games, teams, players, drives, plays, and down conversions.
- Original JSON preservation and SHA-256 payload identity.
- Idempotent imports and protection against overwriting a source key with a different payload.
- Score, yardage, attempt, and scoreboard-rollback reconciliation.
- Exception resolution and waiver, certification gates, and operator audit events.
- Team, season, play-family, kicking, and down-conversion research with CSV export.
- Optional Microsoft Entra ID authentication and application roles.
- xUnit service and HTTP integration tests.
- SQL Server Developer through Docker Compose and a GitHub Actions validation pipeline.
- Fabric implementation assets for OneLake, Data Factory, Warehouse, Power BI, DAX, and KQL.

The included Creighton at Marquette game is an actual Viperball export with 92 plays, 65 player records, 15 drives, and a genuine scoreboard-rollback review case.

## Run locally

### Docker Compose

Requirements: Docker Desktop or Docker Engine with Compose.

```bash
cp .env.example .env
# Replace the local SQL password in .env.
docker compose up --build
```

Open `http://localhost:8080`. SQL Server Developer listens on port 1433. The app applies EF Core migrations at startup and loads the real sample once. Stop with `docker compose down`. Add `--volumes` only when you intentionally want to delete the local database.

### Without Docker

Requirements: .NET SDK 10.0.404 or a compatible feature release and a SQL Server instance.

```bash
dotnet tool restore
dotnet user-secrets set "ConnectionStrings:ViperballRecords" "Server=localhost,1433;Database=ViperballRecords;User Id=sa;Password=YOUR_LOCAL_PASSWORD;TrustServerCertificate=True" --project src/Viperball.DataServices
ASPNETCORE_ENVIRONMENT=Development dotnet run --project src/Viperball.DataServices
```

For a zero-database demonstration:

```bash
ASPNETCORE_ENVIRONMENT=Development Persistence__Provider=InMemory dotnet run --project src/Viperball.DataServices
```

InMemory storage is process-local and disappears on restart. It is for tests and demonstrations, not production persistence.

## Validate

```bash
dotnet restore Viperball.DataServices.slnx
dotnet build Viperball.DataServices.slnx --no-restore
dotnet test Viperball.DataServices.slnx --no-build --no-restore
dotnet ef migrations script --project src/Viperball.DataServices --idempotent --output artifacts/migration.sql
```

See [local development](docs/local-development.md) for the read-only Viperball SQLite exporter and API ingestion example.

## Architecture

```mermaid
flowchart LR
    V[Viperball Python engine] -->|read-only SQLite export| E[Export utility]
    E -->|original JSON| A[ASP.NET Core ingestion API]
    U[Records operator] -->|Blazor Server| S[Administration services]
    A --> R[Validation and reconciliation]
    R --> Q[(SQL Server operational records)]
    S --> Q
    Q -->|certified copies| F[Fabric OneLake and Warehouse]
    F --> P[Power BI and KQL research]
    ID[Microsoft Entra ID] -.optional identity.-> A
    ID -.optional identity.-> S
```

SQL Server is authoritative for operational status, exception decisions, and certification. Fabric is a downstream research copy. Power BI never writes back. The full decision record is in [architecture](docs/architecture.md).

## Documentation

- [Viperball integration contract](docs/viperball-contract.md)
- [Local development and deployment](docs/local-development.md)
- [HTTP API](docs/api.md)
- [Microsoft architecture and terminology](docs/architecture.md)
- [Entra ID setup](docs/entra-id.md)
- [Fabric and Power BI setup](docs/fabric.md)
- [Incremental learning path](docs/learning-path.md)

## Cloud boundary

The local application, SQL Server Developer container, tests, and CI definition require no paid Fabric resources. Fabric, Power BI service, Data Factory, Warehouse, and OneLake steps are manual and require explicit owner approval before a capacity or trial is started. Microsoft documented a 60-day Fabric trial when this repository was prepared; verify [current trial terms](https://learn.microsoft.com/fabric/fundamentals/fabric-trial) before acting. Nothing in this repository starts a trial, creates a capacity, or publishes a report.

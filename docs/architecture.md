# Architecture and Microsoft terminology

## Responsibility boundary

Viperball owns gameplay, simulation, persistence of live sessions, and its existing CSV exports. Viperball Data Services owns the administrative life cycle after a game export exists.

| Concern | Owner |
|---|---|
| Simulate plays and seasons | Python Viperball engine |
| Read stored `box_score` blobs | Sidecar export utility, read-only |
| Validate, reconcile, certify, audit | ASP.NET Core and Blazor sidecar |
| Operational queries and transactions | EF Core and SQL Server |
| Large historical research copies | Fabric OneLake, notebooks, Warehouse |
| Committee visualization | Power BI and DAX |
| Optional interactive telemetry research | KQL database |

There is no shared database between Python and .NET. The integration unit is an immutable game JSON document plus source metadata.

## Request path

1. An operator selects a JSON file, or an HTTP client posts one.
2. `GameIngestionService` calculates SHA-256, creates an `IngestionBatch`, parses the document, and checks `(SourceSystem, SourceKey)`.
3. An identical retry returns the existing game and records a duplicate batch. A different payload under the same source key is rejected.
4. The service maps team, player, drive, play, and down-conversion children while retaining `RawJson` on the game.
5. `ReconciliationService` records findings as `RecordException` rows. It does not silently repair evidence.
6. `GameAdminService` closes findings with notes and certifies a specific payload hash. Open errors block certification.
7. Research queries use stored evidence. Certification restricts the default research population.

## C# and ASP.NET Core

C# is the application language. ASP.NET Core hosts two interface styles in one process:

- **Blazor Server** renders the operator UI. Interactive components run on the server over a SignalR connection. EF Core services remain server-side.
- **Minimal APIs** expose JSON ingestion, record administration, and research endpoints. They are small route handlers rather than MVC controllers.

`Program.cs` composes dependency injection, authentication, authorization, health checks, and endpoint mapping. `OperatorContext` turns either the local development identity or Entra role claims into an application operator.

## EF Core and SQL Server

EF Core is the object-relational mapper. `ViperballDbContext` defines entity relationships, indexes, enum conversion, decimal precision, and long JSON columns. A migration translates that model into versioned SQL schema changes.

SQL Server is the operational system of record. It provides transactional writes, uniqueness, relationships, querying, backups, and a supported production path. The InMemory provider is only a lightweight test substitute. It does not emulate every SQL Server behavior, so migration SQL and container startup remain separate verification steps.

The initial migration creates 11 application and migration-history tables. Generate an idempotent deployment script with:

```bash
dotnet ef migrations script --project src/Viperball.DataServices --idempotent --output migration.sql
```

Apply migrations through the application at startup or through a controlled release step. Never use `EnsureCreated` for a SQL Server production database.

## Identity and authorization

Microsoft Entra ID supplies authenticated identities and app role claims. Authentication answers who the operator is. Authorization answers whether that operator may import, close findings, or certify.

- `Records.Admin`: ingestion and exception decisions.
- `Records.Certifier`: certification.
- Local mode: `local.admin` holds both roles so the complete workflow can be learned without a tenant.

Audit actor names are evidence of an action, not a replacement for authentication. Production mode should enable Entra and use managed secrets.

## Fabric, OneLake, Data Factory, and Warehouse

- **Microsoft Fabric** is the analytics platform that groups storage, integration, warehousing, and reporting experiences.
- **OneLake** is the organization-level data lake. A lakehouse exposes files and managed Delta tables through OneLake.
- **Data Factory** orchestrates copies and notebook execution. It moves evidence; it does not certify it.
- **Delta** adds ACID transactions and merge behavior to parquet-backed lakehouse tables.
- **Warehouse** provides SQL tables and views for governed analytical queries. The `gold` views filter to certified games.
- **Power BI** provides semantic modeling and reports. **DAX** defines measures such as yards per play and kick value.
- **KQL** provides an optional query path for interactive exploration. It is not required for the SQL and Power BI path.

Bronze, silver, and gold describe refinement stages, not three separate products. Bronze preserves original files. Silver normalizes rows. Gold presents research-ready certified facts.

## Audit and certification semantics

Certification means an authorized operator reviewed a specific payload and accepted it for research. It does not mean Viperball produced a perfect simulation or that every warning was resolved. Warnings may be certified with a note. Errors require explicit closure first. A waiver means the reviewer accepts a known discrepancy; the original JSON and finding remain intact.

## Environments and deployment

Local development uses Docker Compose, SQL Server Developer, and optional InMemory tests. A production web deployment should provide SQL Server connectivity, HTTPS, Entra settings, and secrets through the host rather than source control. Compose is a learning stack, not a high-availability production design.

GitHub Actions restores, builds, tests, publishes, generates migration SQL, and validates Compose. It does not deploy or provision Azure resources.

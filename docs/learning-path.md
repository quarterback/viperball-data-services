# Incremental learning path

Each stage produces working software and one Microsoft concept you can explain.

## Stage 1: C# and the Viperball contract

**Build**: Run the InMemory application and inspect the real sample.

**Learn**: Records and classes, nullable types, dependency injection, async methods, `System.Text.Json`, and LINQ.

**Explain**: The sidecar accepts an existing result document. It does not know how to simulate Viperball.

**Verify**: All xUnit tests pass, including score rollback and lateral-yard reconciliation.

## Stage 2: EF Core and SQL Server

**Build**: Start Compose, inspect the initial migration, and restart without losing records.

**Learn**: `DbContext`, entity graphs, navigation properties, migrations, transactions, unique indexes, and decimal precision.

**Explain**: `GameRecord` owns normalized children and original JSON. `IngestionBatch` records every attempt. Certification points to a payload hash.

**Verify**: Ingest the same file twice. The second attempt is a duplicate, not a second game.

## Stage 3: ASP.NET Core and Blazor

**Build**: Ingest through Swagger, then resolve the rollback in Blazor and certify the game.

**Learn**: Minimal API route handlers, HTTP status codes, interactive server rendering, forms, scoped services, and health checks.

**Explain**: Blazor and the API call the same application services, so browser and HTTP behavior share validation and audit rules.

**Verify**: Open errors block certification. A waiver with a note permits it.

## Stage 4: Entra ID

**Build**: Register a development app, assign both roles to one test user, and sign in.

**Learn**: OpenID Connect, tenants, client IDs, redirect URIs, claims, app roles, authentication, and authorization.

**Explain**: Authentication establishes the operator. App roles authorize actions. Audit history records what happened.

**Verify**: Removing `Records.Certifier` blocks certification even for an authenticated administrator.

## Stage 5: OneLake, Spark, and Data Factory

**Build**: After cloud approval, load bronze JSON, run the notebook, and orchestrate it with Data Factory.

**Learn**: Lakehouse files, Delta tables, idempotent merge, pipeline dependencies, gateways, and parameters.

**Explain**: Bronze preserves evidence. Silver normalizes it. Data Factory coordinates movement, not certification.

**Verify**: Re-run the notebook and confirm that merges do not duplicate game, team, or play rows.

## Stage 6: Warehouse, Power BI, DAX, and KQL

**Build**: Create research and gold schemas, load certified rows, and build the committee report.

**Learn**: SQL views, semantic models, relationships, filter context, DAX measures, sample-size denominators, and optional KQL.

**Explain**: SQL Server answers operational questions. Warehouse and Power BI answer certified historical questions at analytical scale.

**Verify**: Team totals match the sidecar. Every rate retains its denominator. Lateral yards are never added twice.

## Terms to practice explaining

- **Sidecar**: A separate application that adds administration around an existing system without replacing it.
- **Idempotency**: Repeating the same import has the same result and creates no duplicate game.
- **Reconciliation**: Comparing independent evidence fields and recording discrepancies.
- **Certification**: An authorized decision about a specific payload, not a simulation rerun.
- **Migration**: Versioned database schema change generated from the EF model.
- **OneLake**: Fabric’s unified data lake foundation.
- **Delta**: Transactional table format used by lakehouses.
- **Warehouse**: SQL analytical store in Fabric.
- **DAX**: Measure and query language for Power BI semantic models.
- **KQL**: Query language for interactive analytics in a KQL database.

# Local development and deployment

## Prerequisites

- .NET SDK 10.0.404 or a compatible 10.0 feature release.
- Docker with Compose for the SQL Server Developer stack, or an existing SQL Server.
- Python 3.10 or newer only for the optional read-only export utility. It uses the standard library.

No Azure subscription is needed for local development.

## Compose stack

```bash
cp .env.example .env
# Edit .env and choose a strong disposable local password.
docker compose up --build
```

Open `http://localhost:8080`. The application waits for SQL Server health, applies migrations, and seeds the sample only when no games exist. The SQL container uses `MSSQL_PID=Developer`, which is for development and testing, not production licensing.

Useful commands:

```bash
docker compose ps
docker compose logs -f app
docker compose logs -f sqlserver
curl --fail http://localhost:8080/health
docker compose down
```

`sqlserver-data` is a named volume. `docker compose down --volumes` deletes it permanently.

## Direct .NET development

Store the local SQL password in user secrets, not `appsettings.json`:

```bash
dotnet tool restore
dotnet user-secrets set "ConnectionStrings:ViperballRecords" "Server=localhost,1433;Database=ViperballRecords;User Id=sa;Password=YOUR_LOCAL_PASSWORD;TrustServerCertificate=True" --project src/Viperball.DataServices
ASPNETCORE_ENVIRONMENT=Development dotnet run --project src/Viperball.DataServices
```

Development mode enables Swagger at `/swagger` and sample loading. The default environment is Production, so Swagger is not exposed there.

For an ephemeral UI demonstration:

```bash
ASPNETCORE_ENVIRONMENT=Development Persistence__Provider=InMemory dotnet run --project src/Viperball.DataServices
```

## Export actual Viperball games

Run the utility against a copy or a quiescent local Viperball database:

```bash
python3 tools/export_viperball_box_scores.py /path/to/viperball/data/viperball.db .viperball-data/exports --session SESSION_ID --season 2026
```

The output includes one original JSON file per box score and `manifest.json`. The manifest carries `source_key`, `week`, `season`, file name, size, and hash. The source database is never modified.

Ingest one exported file:

```bash
curl --fail-with-body -X POST http://localhost:8080/api/ingestion/games \
  -H 'Content-Type: application/json' \
  -H 'X-Season: 2026' \
  -H 'X-Week: 3' \
  -H 'X-Source-Key: SESSION_ID__w3__Away_at_Home' \
  -H 'X-File-Name: game.json' \
  --data-binary @.viperball-data/exports/HASHED_FILE_NAME.json
```

## Tests and migration

```bash
dotnet restore Viperball.DataServices.slnx
dotnet build Viperball.DataServices.slnx --no-restore
dotnet test Viperball.DataServices.slnx --no-build --no-restore
dotnet ef migrations script --project src/Viperball.DataServices --startup-project src/Viperball.DataServices --idempotent --output migration.sql
```

After changing entities:

```bash
dotnet ef migrations add DescriptiveChangeName --project src/Viperball.DataServices --output-dir Data/Migrations
dotnet ef database update --project src/Viperball.DataServices
```

Review generated migration code before applying it. Never use `db:push --force` or drop tables to repair a development migration with data you need.

## Release

```bash
dotnet publish src/Viperball.DataServices/Viperball.DataServices.csproj --configuration Release --output artifacts/publish
```

A production host must supply the SQL connection, Entra configuration, HTTPS, and secrets. Do not commit `.env`, user secrets, tokens, or production credentials. The Compose file is a local learning environment, not a cloud deployment template.

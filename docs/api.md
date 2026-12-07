# HTTP API

Development Swagger UI is available at `/swagger`. JSON ingestion accepts a body up to 10 MB.

## Endpoints

| Method | Path | Purpose |
|---|---|---|
| GET | `/health` | Database health check |
| POST | `/api/ingestion/games` | Import original Viperball JSON |
| GET | `/api/games?search=&season=` | Search game records |
| GET | `/api/games/{id}` | Full game and audit detail |
| GET | `/api/games/{id}/export` | Download preserved JSON |
| POST | `/api/exceptions/{id}/close` | Resolve or waive a finding |
| POST | `/api/games/{id}/certify` | Certify the current payload hash |
| GET | `/api/research/team-summary?season=&team=` | Team comparison rows |
| GET | `/api/research/season-trends?season=` | Season trend rows |
| GET | `/api/research/play-families?season=` | Play-family outcomes |
| GET | `/api/research/export?season=&team=` | Team research CSV |

## Ingestion metadata

Optional headers:

- `X-Season`
- `X-Week`
- `X-Source-Key`
- `X-Source-System`, default `Viperball`
- `X-File-Name`
- `X-Home-Team` and `X-Away-Team` for legacy numeric score objects

A new game returns `201 Created`. An identical retry returns `200 OK` with `isDuplicate: true`. Invalid JSON, conflicting source keys, and authorization failures return errors rather than replacing evidence.

## Close an exception

```json
{
  "waive": true,
  "note": "Reviewed play 72. Bonus-possession reset is expected; retained as source evidence."
}
```

`waive: false` records a resolution. Both paths require a meaningful note and the `Records.Admin` role.

## Certify a game

```json
{
  "note": "Reviewed score ledger, team totals, and waived rollback finding."
}
```

Open errors block certification. Open warnings require a note. Certification stores operator, timestamp, note, and payload hash. When Entra is disabled, the local development identity is `local.admin` with both application roles.

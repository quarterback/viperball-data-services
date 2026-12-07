# OneLake research layout

Use one Fabric lakehouse named `viperball_research`. Keep operational SQL Server as the certification system. OneLake receives copies for research and never sends changes back to Viperball or the operational database.

| Zone | OneLake path | Format | Purpose |
|---|---|---|---|
| Bronze | `Files/bronze/viperball/games/season={season}/` | Original JSON plus manifest | Immutable evidence exactly as received |
| Silver | `Tables/silver_games` | Delta | One row per game and payload hash |
| Silver | `Tables/silver_team_game_stats` | Delta | One row per team per game |
| Silver | `Tables/silver_plays` | Delta | Play ledger with score deltas |
| Silver | `Tables/silver_exceptions` | Delta | Reconciliation findings and decisions |
| Gold | Warehouse `gold` views | SQL views | Certified research facts for Power BI |

Recommended partition columns are `season` for games and team statistics, and `game_id` for play-level merges. Do not partition small learning datasets by team or date unless measured file sizes justify it.

Bronze files are retained even after a waiver. A waiver records an administrative decision; it does not alter source evidence. Silver upserts by `source_system + source_key + payload_hash`. Gold research reads certified games only by default.

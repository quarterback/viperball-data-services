# Viperball integration contract

## Source inspected

The integration was designed against `quarterback/viperball` commit `0793dbc57d51069df845a4e5fa9ed99b9092fd6e`, dated December 6, 2026. The main references were `ENGINE_README.md`, `engine/db.py`, `engine/export.py`, `engine/box_score_ledger.py`, and `examples/analysis_creighton_at_marquette.json`.

## Result document

The sidecar consumes the existing full game result contract:

- `final_score`
- `stats`
- `player_stats`
- `drive_summary`
- `play_by_play`
- `down_conversions`, when supplied inside team statistics

The source may use side-based or team-name-based statistics containers. `ViperballJson` accommodates both without changing the source document.

## SQLite source

Viperball stores box scores in the `saves` table with `save_type = 'box_score'`. The source key follows:

```text
{session_id}__w{week}__{away_team}_at_{home_team}
```

`tools/export_viperball_box_scores.py` opens SQLite with URI `mode=ro` and `PRAGMA query_only = ON`. It does not import `engine.db`, enable WAL, create tables, or write to the source database. It exports exact payload text and places source metadata in `manifest.json`.

## Reconciliation rules ported as administration

The sidecar ports administrative concepts from the box-score ledger, not game mechanics.

- Score snapshots are evidence for awarded points and scoring side.
- Negative score movement is flagged as `SCORE_ROLLBACK`.
- Final scores are compared with the last available score snapshot.
- Missing snapshots are review findings.
- Total yards equal rushing yards plus kick-pass yards, allowing a 0.11 rounding tolerance.
- Lateral yards are already included in rushing yards and must not be added again.
- Made or completed counts cannot exceed attempts.
- Scores must be nonnegative half-point increments.

The sample’s play 72 resets both scores to zero on a bonus possession. Play 73 restores home 9 and away 42. This creates a legitimate rollback review item without creating a final-score mismatch.

## Identity and corrections

`(SourceSystem, SourceKey)` is unique. Identical JSON produces the same SHA-256 hash and is treated as an idempotent retry. Corrected JSON under the same key is rejected so a certified record cannot be silently replaced. Export the correction under a new source key and preserve the administrative history.

## Out of scope

The sidecar does not calculate new plays, simulate possessions, manage challenges, generate ratings, alter timeouts, or persist Viperball session state. Those remain engine concerns.

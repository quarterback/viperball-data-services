# Power BI report specification

Create `viperball_rules_research.pbip` in Power BI Desktop after connecting to the Fabric Warehouse. Use Direct Lake on SQL when available in the selected capacity; otherwise use Import mode for the small learning dataset. No report is auto-published by this repository.

## Model

- `GoldGames` one-to-many `GoldTeamGameStats` on `game_id`.
- `GoldGames` one-to-many `GoldPlayFamilies` on `game_id`.
- A role-playing date table is optional. Start with `season` and `week` rather than introducing a surrogate calendar with no research need.
- Hide operational columns such as `raw_json`, `resolution_note`, and operator names from the report model.
- Default every page to `is_certified = True`. Provide a separate administrative page for uncertified analysis with a visible warning.

## Pages

1. **Committee overview**: games, certified games, open errors, scoring, total yards, and certification coverage.
2. **Team comparison**: slicers for season and team; clustered bars for points for/against; table for kick-pass and lateral efficiency.
3. **Rules laboratory**: play-family outcomes, down conversion, drop-kick and place-kick value. Include sample size next to every rate.
4. **Season history**: weekly scoring and yardage lines with certification status tooltip.
5. **Evidence drill-through**: game, source key, payload hash, score snapshots, and exception history. Never edit from Power BI.

## Validation checks

- A game contributes two team rows.
- Certified games exclude open errors because certification is blocked until errors close.
- Points per kick attempt use attempts as denominator, not made kicks.
- Lateral yards are not added to total yards.

# Fabric, Warehouse, Power BI, and KQL setup

These steps are manual. Do not start a Fabric trial, purchase capacity, or create billable resources without explicit owner approval. The application and all tests run locally without Fabric.

Microsoft documented a 60-day Fabric trial when this repository was prepared. Confirm [current trial terms](https://learn.microsoft.com/fabric/fundamentals/fabric-trial), expiration behavior, and organizational policy before enabling it.

## 1. Create the workspace and lakehouse

After approval, create a Fabric workspace named `Viperball Research` and a lakehouse named `viperball_research`. Build the folder and table layout in `fabric/onelake-layout.md`.

Copy exported original JSON into:

```text
Files/bronze/viperball/games/season=2026/
```

Keep the export manifest alongside the files. Bronze is evidence storage, not a substitute for operational SQL Server.

## 2. Normalize with the notebook

Import `fabric/notebooks/nb_viperball_bronze_to_silver.ipynb` into Fabric and attach the lakehouse. Set `season` and `bronze_root`, then run the cells in order.

The notebook:

- Reads nested game JSON with Spark.
- Derives source and payload identity.
- Creates game, team-game, and play data frames.
- Calculates score deltas from play snapshots.
- Upserts Delta tables by stable keys.

It does not infer certification, close findings, or simulate games. Operational certification metadata is copied separately.

## 3. Create the Warehouse

Create a Warehouse named `viperball_warehouse`. Run:

1. `fabric/warehouse/001_schema.sql`
2. `fabric/warehouse/002_gold_views.sql`

Load certified operational rows into `research.games` and their related team, play, and exception rows. `gold.games` filters on `certified_at`, so uncertified evidence does not enter default committee views.

The included DDL is deliberately small and portable. Add physical indexes, constraints, or staging procedures only after measuring the actual Fabric workload.

## 4. Build Data Factory orchestration

Create a pipeline named `pl_viperball_operational_to_research` using `fabric/data-factory/pipeline-blueprint.json` as the build sheet. That file is a declarative blueprint, not an importable ARM or Fabric deployment template.

Create the activities in this order:

1. Copy incoming original exports to bronze without overwriting evidence.
2. Run the bronze-to-silver notebook.
3. Copy certified game metadata from operational SQL Server to Warehouse.
4. Add copy activities for `TeamGameStats`, `PlayRecords`, and `RecordExceptions`, filtered to certified game IDs.

For a local SQL Server, Fabric needs an approved on-premises data gateway and a network path. Do not expose a local SQL port directly to the internet for this learning project. For an initial manual exercise, export certified rows to files and upload those instead.

## 5. Build the Power BI report

Follow `fabric/power-bi/report-specification.md` and add the measures in `fabric/power-bi/measures.dax`. Start with a small semantic model:

- `GoldGames`
- `GoldTeamGameStats`
- `GoldPlayFamilyOutcomes`
- `GoldKickingValue`
- `ResearchGames` for certification coverage

Validate game counts and totals against the Blazor research page before publishing. Power BI is read-only. Administration stays in Blazor.

## 6. Optional KQL path

Create a KQL database only if you want to practice KQL or need interactive event-style exploration. Load certified tables with the columns expected by `fabric/kql/rules-research.kql`. The KQL route is optional and duplicates research access, not operational functionality.

## Manual deployment record

For each approved cloud action, record:

- Workspace and item names.
- Capacity type and expiration date, if a trial.
- Connection and gateway names, without secrets.
- Pipeline run ID and row counts.
- Warehouse object script versions.
- Power BI dataset and report validation counts.

Delete or pause resources according to their actual billing model and your approval. Local files and SQL Server remain available without Fabric.

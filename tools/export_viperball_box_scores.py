#!/usr/bin/env python3
"""Export Viperball box_score JSON blobs without importing or modifying the engine."""

from __future__ import annotations

import argparse
import hashlib
import json
import re
import sqlite3
from pathlib import Path


def arguments() -> argparse.Namespace:
    parser = argparse.ArgumentParser(
        description="Read Viperball's SQLite saves table and export box_score payloads."
    )
    parser.add_argument("database", type=Path, help="Path to Viperball's viperball.db")
    parser.add_argument("output", type=Path, help="Directory for JSON files and manifest.json")
    parser.add_argument("--session", help="Only export keys beginning with this session ID")
    parser.add_argument("--user-id", default="default", help="Viperball user_id (default: default)")
    parser.add_argument("--season", type=int, help="Optional season metadata for the manifest")
    return parser.parse_args()


def main() -> None:
    args = arguments()
    database = args.database.expanduser().resolve()
    if not database.is_file():
        raise SystemExit(f"SQLite database not found: {database}")

    # URI read-only mode prevents schema, data, WAL, and journal changes to the source.
    connection = sqlite3.connect(f"{database.as_uri()}?mode=ro", uri=True)
    connection.execute("PRAGMA query_only = ON")
    query = (
        "SELECT save_key, data FROM saves "
        "WHERE user_id = ? AND save_type = 'box_score'"
    )
    parameters: list[str] = [args.user_id]
    if args.session:
        query += " AND save_key LIKE ? ESCAPE '\\'"
        escaped = args.session.replace("\\", "\\\\").replace("%", "\\%").replace("_", "\\_")
        parameters.append(escaped + "\\_\\_%")
    query += " ORDER BY save_key"

    output = args.output.expanduser().resolve()
    output.mkdir(parents=True, exist_ok=True)
    manifest: list[dict[str, object]] = []
    try:
        for save_key, raw_json in connection.execute(query, parameters):
            json.loads(raw_json)  # Validate without changing the preserved payload.
            digest = hashlib.sha256(raw_json.encode("utf-8")).hexdigest()
            filename = f"{digest[:16]}.json"
            (output / filename).write_text(raw_json, encoding="utf-8")
            week_match = re.search(r"__w(\d+)__", save_key)
            manifest.append(
                {
                    "file_name": filename,
                    "source_system": "Viperball",
                    "source_key": save_key,
                    "season": args.season,
                    "week": int(week_match.group(1)) if week_match else None,
                    "sha256": digest,
                    "bytes": len(raw_json.encode("utf-8")),
                }
            )
    finally:
        connection.close()

    (output / "manifest.json").write_text(
        json.dumps({"source_database": str(database), "games": manifest}, indent=2) + "\n",
        encoding="utf-8",
    )
    print(f"Exported {len(manifest)} box scores to {output}")


if __name__ == "__main__":
    main()

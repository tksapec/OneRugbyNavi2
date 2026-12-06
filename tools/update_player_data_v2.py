#!/usr/bin/env python3
"""Create a local draft v2 release after replacing one or more team/archive shards.

This tool never publishes or writes to Git. Changed shard files are supplied as
JSON objects containing `season`, optional `teamId`, and a `players` array.
"""

from __future__ import annotations

import argparse
import json
import sys
from datetime import datetime, timedelta, timezone
from pathlib import Path
from typing import Any

from player_data_v2 import build_release, validate_release


def load_release(root: Path) -> tuple[dict[str, Any], dict[str, bytes]]:
    manifest = json.loads((root / "manifest.json").read_text(encoding="utf-8"))
    files = {item["path"]: (root / item["path"]).read_bytes() for item in manifest["shards"]}
    validate_release(manifest, files)
    return manifest, files


def summarize(old: list[dict[str, Any]], new: list[dict[str, Any]], season: str) -> dict[str, int]:
    before = {str(row.get("playerId")): row for row in old}
    after = {str(row.get("playerId")): row for row in new}
    result = {"added": len(after.keys() - before.keys()), "removed_or_archived": 0,
              "moved": 0, "category_changed": 0, "verification_changed": 0}
    for player_id in before.keys() - after.keys():
        result["removed_or_archived"] += 1
    for player_id in before.keys() & after.keys():
        left, right = before[player_id], after[player_id]
        if (left.get("currentTeamId"), left.get("lifecycleStatus", "active")) != (right.get("currentTeamId"), right.get("lifecycleStatus", "active")):
            result["moved"] += 1
        old_rows = [row for row in left.get("registrationCategories", []) if row.get("season") == season]
        new_rows = [row for row in right.get("registrationCategories", []) if row.get("season") == season]
        if [(row.get("category"), row.get("validFrom"), row.get("validTo")) for row in old_rows] != [(row.get("category"), row.get("validFrom"), row.get("validTo")) for row in new_rows]:
            result["category_changed"] += 1
        if [row.get("verificationStatus") for row in old_rows] != [row.get("verificationStatus") for row in new_rows]:
            result["verification_changed"] += 1
    return result


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, default=Path("player-data"), help="Local v2 release directory")
    parser.add_argument("--output", type=Path, required=True, help="Local draft output directory")
    parser.add_argument("--changed-shard", type=Path, action="append", required=True,
                        help="JSON replacement shard; repeat for both sides of a transfer")
    args = parser.parse_args()
    try:
        source = args.source.resolve()
        output = args.output.resolve()
        if output == source or source in output.parents:
            raise ValueError("output must be separate from the source release")
        manifest, files = load_release(source)
        old_players: list[dict[str, Any]] = []
        for descriptor in manifest["shards"]:
            old_players.extend(json.loads(files[descriptor["path"]])["players"])
        replacement_by_team: dict[str | None, list[dict[str, Any]]] = {}
        for shard_path in args.changed_shard:
            shard = json.loads(shard_path.read_text(encoding="utf-8"))
            if not isinstance(shard, dict) or shard.get("season") != manifest["season"] or not isinstance(shard.get("players"), list):
                raise ValueError(f"invalid replacement shard: {shard_path}")
            team_id = shard.get("teamId")
            if team_id in replacement_by_team:
                raise ValueError(f"duplicate replacement for team/archive shard {team_id}")
            replacement_by_team[team_id] = shard["players"]

        catalog_players = [row for row in old_players if row.get("currentTeamId") not in replacement_by_team and row.get("lifecycleStatus", "active") == "active"]
        catalog_players.extend(row for row in old_players if row.get("lifecycleStatus", "active") != "active" and None not in replacement_by_team)
        for team_id, rows in replacement_by_team.items():
            catalog_players.extend(rows)
        catalog = {"season": manifest["season"], "players": catalog_players,
                   "categoryDefinitions": manifest["categoryDefinitions"],
                   "legacyCategoryCodes": manifest.get("legacyCategoryCodes", {})}
        now = datetime.now(timezone.utc).replace(microsecond=0)
        previous = datetime.fromisoformat(manifest["updatedAtUtc"].replace("Z", "+00:00"))
        updated_at = max(now, previous + timedelta(seconds=1)).isoformat().replace("+00:00", "Z")
        draft, draft_files = build_release(catalog, manifest["revision"] + 1, updated_at)
        validate_release(draft, draft_files)

        if output.exists():
            raise ValueError(f"output already exists: {output}")
        output.mkdir(parents=True)
        for path, content in draft_files.items():
            destination = output / path
            destination.parent.mkdir(parents=True, exist_ok=True)
            destination.write_bytes(content)
        (output / "manifest.json").write_text(json.dumps(draft, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        changes = summarize(old_players, catalog_players, manifest["season"])
        active = [row for row in catalog_players if row.get("lifecycleStatus", "active") == "active"]
        missing_history_sources = sum(1 for row in catalog_players if row.get("representativeHistory") and not any(
            "representativeHistory" in source.get("fields", []) for source in row.get("sources", []) if isinstance(source, dict)))
        unresolved_legacy = sum(1 for row in catalog_players for category in row.get("registrationCategories", [])
                                if category.get("season") in draft.get("legacyCategoryCodes", {}) and
                                category.get("category") in draft["legacyCategoryCodes"][category["season"]] and
                                category.get("verificationStatus") == "conflict")
        print(f"Draft: {output}\nrevision: {manifest['revision']} -> {draft['revision']}\nshards: {len(files)} -> {len(draft_files)}")
        print("diff: " + ", ".join(f"{name}={value}" for name, value in changes.items()))
        print(f"release gate unresolved: representative-history source gaps={missing_history_sources}, legacy conflict records={unresolved_legacy}")
        return 2 if missing_history_sources or unresolved_legacy else 0
    except (OSError, KeyError, TypeError, ValueError, json.JSONDecodeError) as exc:
        print(f"UPDATE FAILED: {exc}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    raise SystemExit(main())

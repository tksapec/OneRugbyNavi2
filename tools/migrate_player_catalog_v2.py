#!/usr/bin/env python3
"""Convert the bundled v1 catalog into reviewable v2 team shards without fact enrichment."""

from __future__ import annotations

import argparse
import json
import re
from pathlib import Path

from player_data_v2 import build_release, canonical_json

ROOT = Path(__file__).resolve().parents[1]


def current_teams() -> list[dict[str, str]]:
    source = (ROOT / "Core" / "OneRugbyNavi2.Core" / "SeasonCatalog.cs").read_text(encoding="utf-8-sig")
    pattern = re.compile(r'new TeamSeasonInfo\("([^"]+)", "(DIV[123])", LeagueOneTeamId: "(\d+)"')
    return [{"name": name, "division": division, "teamId": team_id}
            for name, division, team_id in pattern.findall(source)]


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--input", type=Path, default=ROOT / "Resources/Raw/league-one-players-2026-27.json")
    parser.add_argument("--output", type=Path, default=ROOT / "player-data")
    parser.add_argument("--revision", type=int, required=True)
    parser.add_argument("--season-teams", type=Path, help="JSON array of explicit season team definitions; defaults to the app's current season catalog")
    args = parser.parse_args()

    catalog = json.loads(args.input.read_text(encoding="utf-8-sig"))
    teams = json.loads(args.season_teams.read_text(encoding="utf-8")) if args.season_teams else current_teams()
    catalog["teams"] = teams
    args.output.mkdir(parents=True, exist_ok=True)
    manifest_path = args.output / "manifest.json"
    existing_manifest = json.loads(manifest_path.read_text(encoding="utf-8")) if manifest_path.exists() else None
    if existing_manifest and args.revision < existing_manifest.get("revision", 0):
        raise SystemExit("Refusing to lower the existing distribution revision")
    if existing_manifest and args.revision == existing_manifest.get("revision"):
        catalog_revision_time = existing_manifest.get("updatedAtUtc")
    else:
        catalog_revision_time = None
    manifest, shards = build_release(catalog, args.revision, catalog_revision_time)
    if manifest_path.exists():
        old_manifest = existing_manifest
        if args.revision == old_manifest.get("revision", 0):
            if old_manifest != manifest:
                raise SystemExit("Refusing to change manifest content without increasing the revision")
            output_root = args.output.resolve()
            for relative_path, expected_content in shards.items():
                destination = (args.output / relative_path).resolve()
                if not destination.is_relative_to(output_root):
                    raise SystemExit(f"Refusing to validate a shard outside the release directory: {relative_path}")
                if not destination.is_file() or destination.read_bytes() != expected_content:
                    raise SystemExit(f"The same-revision release has a missing or changed immutable shard: {relative_path}")
            print("Manifest is already at this revision; no files changed.")
            return 0
    (args.output / "snapshots").mkdir(exist_ok=True)
    for relative_path, content in shards.items():
        destination = args.output / relative_path
        destination.parent.mkdir(parents=True, exist_ok=True)
        if destination.exists() and destination.read_bytes() != content:
            raise SystemExit(f"Refusing to overwrite an immutable shard: {destination}")
        destination.write_bytes(content)
    manifest_bytes = canonical_json(manifest)
    temporary = manifest_path.with_suffix(".json.tmp")
    temporary.write_bytes(manifest_bytes)
    temporary.replace(manifest_path)
    print(f"Season: {manifest['season']}; revision: {manifest['revision']}; players: {manifest['playerCount']}; teams: {len(manifest['teams'])}; shards: {len(shards)}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

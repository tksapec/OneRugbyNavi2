#!/usr/bin/env python3
"""Validate a v2 player-data release and print category evidence coverage by team."""

from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

from player_data_v2 import MAX_RELEASE_BYTES, MAX_SHARD_BYTES, safe_shard_path, validate_release

MAX_MANIFEST_BYTES = 128 * 1024


def read_release_files(manifest: dict, root: Path) -> dict[str, bytes]:
    season = manifest.get("season", "")
    descriptors = manifest.get("shards")
    if not isinstance(descriptors, list) or len(descriptors) > 256:
        raise ValueError("shards must be an array with at most 256 entries")

    resolved_root = root.resolve(strict=True)
    files: dict[str, bytes] = {}
    total_bytes = 0
    for descriptor in descriptors:
        if not isinstance(descriptor, dict):
            raise ValueError("shard descriptor must be an object")
        path, team_id = descriptor.get("path"), descriptor.get("teamId")
        safe = safe_shard_path(path, season, team_id) if team_id is not None else safe_shard_path(path, season)
        if not safe:
            raise ValueError(f"unsafe shard path: {path}")
        if path in files:
            raise ValueError(f"duplicate shard path: {path}")
        shard_path = (root / path).resolve(strict=True)
        if not shard_path.is_relative_to(resolved_root):
            raise ValueError(f"unsafe shard path: {path}")
        size = shard_path.stat().st_size
        declared_size = descriptor.get("byteLength")
        if size > MAX_SHARD_BYTES or not isinstance(declared_size, int) or isinstance(declared_size, bool) or declared_size != size:
            raise ValueError(f"shard size mismatch: {path}")
        total_bytes += size
        if total_bytes > MAX_RELEASE_BYTES:
            raise ValueError("release exceeds maximum aggregate shard size")
        files[path] = shard_path.read_bytes()
    return files


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("manifest", nargs="?", type=Path, default=Path("player-data/manifest.json"))
    args = parser.parse_args()
    manifest_path = args.manifest.resolve()
    root = manifest_path.parent
    try:
        if manifest_path.stat().st_size > MAX_MANIFEST_BYTES:
            raise ValueError(f"manifest exceeds {MAX_MANIFEST_BYTES} bytes")
        manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
        if not isinstance(manifest, dict):
            raise ValueError("manifest must be an object")
        files = read_release_files(manifest, root)
        validate_release(manifest, files)
        print(f"Valid v2 release: season={manifest['season']} revision={manifest['revision']} players={manifest['playerCount']} teams={len(manifest['teams'])} shards={len(files)}")
        definitions = manifest["categoryDefinitions"]
        legacy = manifest.get("legacyCategoryCodes", {})
        representative_history_source_gaps = 0
        legacy_conflict_records = 0
        for team in manifest["teams"]:
            active = official = secondary = unverified = conflict = 0
            for descriptor in manifest["shards"]:
                if descriptor.get("teamId") != team["teamId"]:
                    continue
                shard = json.loads(files[descriptor["path"]])
                for player in shard["players"]:
                    active += 1
                    if player.get("representativeHistory") and not any(
                        "representativeHistory" in (source.get("fields") or [])
                        for source in player.get("sources", []) if isinstance(source, dict)
                    ):
                        representative_history_source_gaps += 1
                    rows = [row for row in player.get("registrationCategories", []) if row.get("season") == manifest["season"]]
                    if not rows:
                        unverified += 1
                    elif any(row.get("verificationStatus") == "conflict" for row in rows):
                        conflict += 1
                    elif any(row.get("verificationStatus") == "official" for row in rows):
                        official += 1
                    elif any(row.get("verificationStatus") == "secondary" for row in rows):
                        secondary += 1
                    else:
                        unverified += 1
                    legacy_conflict_records += sum(1 for row in rows
                        if row.get("verificationStatus") == "conflict" and
                        row.get("category") in legacy.get(row.get("season"), []))
            print(f"{team['teamId']} {team['name']}: active={active} official={official} secondary={secondary} unverified={unverified} conflict={conflict}")
        for season, codes in legacy.items():
            print(f"Legacy category codes retained for review ({season}): {', '.join(codes)}")
        print(f"Unresolved data review: representative-history source gaps={representative_history_source_gaps}, legacy conflict records={legacy_conflict_records}")
        return 0
    except (OSError, KeyError, TypeError, ValueError, json.JSONDecodeError) as exc:
        print(f"INVALID: {exc}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    raise SystemExit(main())

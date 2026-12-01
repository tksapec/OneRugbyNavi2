#!/usr/bin/env python3
"""Validate a v2 player-data release and print category evidence coverage by team."""

from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

from player_data_v2 import validate_release


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("manifest", nargs="?", type=Path, default=Path("player-data/manifest.json"))
    args = parser.parse_args()
    manifest_path = args.manifest.resolve()
    root = manifest_path.parent
    try:
        manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
        files = {descriptor["path"]: (root / descriptor["path"]).read_bytes() for descriptor in manifest["shards"]}
        validate_release(manifest, files)
        print(f"Valid v2 release: season={manifest['season']} revision={manifest['revision']} players={manifest['playerCount']} teams={len(manifest['teams'])} shards={len(files)}")
        definitions = manifest["categoryDefinitions"]
        legacy = manifest.get("legacyCategoryCodes", {})
        for team in manifest["teams"]:
            active = official = secondary = unverified = conflict = 0
            for descriptor in manifest["shards"]:
                if descriptor.get("teamId") != team["teamId"]:
                    continue
                shard = json.loads(files[descriptor["path"]])
                for player in shard["players"]:
                    active += 1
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
            print(f"{team['teamId']} {team['name']}: active={active} official={official} secondary={secondary} unverified={unverified} conflict={conflict}")
        for season, codes in legacy.items():
            print(f"Legacy category codes retained for review ({season}): {', '.join(codes)}")
        return 0
    except (OSError, KeyError, TypeError, ValueError, json.JSONDecodeError) as exc:
        print(f"INVALID: {exc}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    raise SystemExit(main())

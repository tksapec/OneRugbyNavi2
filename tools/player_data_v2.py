#!/usr/bin/env python3
"""Build and validate immutable, team-sharded player catalog releases (format v2)."""

from __future__ import annotations

import hashlib
import json
import re
from datetime import datetime, timezone
from pathlib import PurePosixPath
from typing import Any

FORMAT_VERSION = 2
MAX_SHARD_BYTES = 512 * 1024
MAX_RELEASE_BYTES = 16 * 1024 * 1024
SEASON_RE = re.compile(r"^\d{4}-\d{2}$")
SHA_RE = re.compile(r"^[0-9a-f]{64}$")
SAFE_ID_RE = re.compile(r"^[A-Za-z0-9_-]{1,64}$")


def canonical_json(value: Any) -> bytes:
    return (json.dumps(value, ensure_ascii=False, sort_keys=True, separators=(",", ":")) + "\n").encode("utf-8")


def safe_shard_path(path: str, season: str, team_id: str | None = None) -> bool:
    if not isinstance(path, str) or len(path) > 240 or "\\" in path or "%" in path or ":" in path:
        return False
    parts = path.split("/")
    if any(not part or part in (".", "..") for part in parts):
        return False
    if team_id is None:
        return len(parts) == 4 and parts[:2] == ["snapshots", season] and parts[2] == "archive" and SHA_RE.fullmatch(parts[3].removesuffix(".json")) is not None and parts[3].endswith(".json")
    return (len(parts) == 5 and parts[:3] == ["snapshots", season, "teams"] and
            parts[3] == team_id and SAFE_ID_RE.fullmatch(team_id) is not None and
            SHA_RE.fullmatch(parts[4].removesuffix(".json")) is not None and parts[4].endswith(".json"))


def _source_is_category_evidence(player: dict[str, Any]) -> list[dict[str, Any]]:
    return [
        {"publisher": source.get("publisher", ""), "url": source.get("url", ""),
         "publishedAt": None, "checkedOn": source.get("checkedOn"),
         "fields": ["registrationCategories"]}
        for source in player.get("sources", [])
        if isinstance(source, dict) and "registrationCategories" in (source.get("fields") or [])
    ]


def normalize_player(player: dict[str, Any]) -> dict[str, Any]:
    """Keep legacy facts intact while adding explicit lifecycle and provenance fields."""
    result = dict(player)
    result.setdefault("lifecycleStatus", "active")
    result.setdefault("externalIds", {"leagueone": player.get("leagueOnePlayerId", "")})
    result.setdefault("teamHistory", [])
    result["registrationCategories"] = [
        {"season": row.get("season", ""), "category": row.get("category", ""),
         "verificationStatus": row.get("verificationStatus", "unverified"),
         "sources": row.get("sources", _source_is_category_evidence(player)),
         "validFrom": row.get("validFrom"), "validTo": row.get("validTo")}
        for row in player.get("registrationCategories", [])
    ]
    return result


def _validate_category(row: Any, player_id: str, errors: list[str]) -> None:
    if not isinstance(row, dict):
        errors.append(f"{player_id}: category record is not an object")
        return
    if not isinstance(row.get("season"), str) or not valid_season(row.get("season", "")):
        errors.append(f"{player_id}: invalid category season")
    if not isinstance(row.get("category"), str) or not re.fullmatch(r"[A-Z0-9-]{1,24}", row["category"]):
        errors.append(f"{player_id}: invalid category code")
    if row.get("verificationStatus") not in {"official", "secondary", "unverified", "conflict"}:
        errors.append(f"{player_id}: invalid category verification status")
    if not isinstance(row.get("sources", []), list):
        errors.append(f"{player_id}: category sources must be an array")
    elif row.get("verificationStatus") in {"official", "secondary"} and not row.get("sources"):
        errors.append(f"{player_id}: confirmed category has no supporting source")
    for source in row.get("sources", []) if isinstance(row.get("sources", []), list) else []:
        if (not isinstance(source, dict) or not str(source.get("url", "")).startswith("https://") or
                not isinstance(source.get("publisher"), str) or not source["publisher"].strip() or
                not isinstance(source.get("fields"), list) or not source["fields"] or
                not all(isinstance(field, str) and field for field in source["fields"])):
            errors.append(f"{player_id}: invalid category source")
        elif source.get("checkedOn") is not None and not valid_date(source["checkedOn"]):
            errors.append(f"{player_id}: invalid category source checkedOn")
        elif source.get("publishedAt") is not None and not valid_date(source["publishedAt"]):
            errors.append(f"{player_id}: invalid category source publishedAt")
        elif row.get("verificationStatus") in {"official", "secondary"} and "registrationCategories" not in source.get("fields", []):
            errors.append(f"{player_id}: confirmed category source does not support the category field")
    for field in ("validFrom", "validTo"):
        value = row.get(field)
        if value is not None and not valid_date(value):
            errors.append(f"{player_id}: invalid {field}")
    start, end = row.get("validFrom"), row.get("validTo")
    if start is not None and end is not None and valid_date(start) and valid_date(end) and start > end:
        errors.append(f"{player_id}: validFrom is after validTo")


def valid_season(value: Any) -> bool:
    if not isinstance(value, str) or not SEASON_RE.fullmatch(value):
        return False
    start, suffix = int(value[:4]), int(value[5:])
    return suffix == (start + 1) % 100


def valid_date(value: Any) -> bool:
    if not isinstance(value, str) or not re.fullmatch(r"\d{4}-\d{2}-\d{2}", value):
        return False
    try:
        datetime.strptime(value, "%Y-%m-%d")
        return True
    except ValueError:
        return False


def build_release(catalog: dict[str, Any], revision: int, updated_at: str | None = None) -> tuple[dict[str, Any], dict[str, bytes]]:
    season = catalog.get("season", "")
    if not valid_season(season):
        raise ValueError("season must use continuous YYYY-YY format")
    if not isinstance(revision, int) or isinstance(revision, bool) or revision < 1:
        raise ValueError("revision must be a positive integer")
    players = catalog.get("players")
    if not isinstance(players, list) or not players:
        raise ValueError("players must be a non-empty array")
    grouped: dict[str, list[dict[str, Any]]] = {}
    archive: list[dict[str, Any]] = []
    seen: set[str] = set()
    seen_league_ids: set[str] = set()
    teams: dict[str, dict[str, str]] = {}
    for team in catalog.get("teams", []):
        if not isinstance(team, dict) or not SAFE_ID_RE.fullmatch(str(team.get("teamId", ""))):
            raise ValueError("team definitions need a safe teamId")
        team_id = str(team["teamId"])
        if team_id in teams:
            raise ValueError(f"duplicate team definition: {team_id}")
        teams[team_id] = {"teamId": team_id, "name": str(team.get("name", "")),
                          "division": str(team.get("division", ""))}
    errors: list[str] = []
    for raw in players:
        if not isinstance(raw, dict):
            errors.append("player entry is not an object")
            continue
        player = normalize_player(raw)
        player_id = str(player.get("playerId", ""))
        if not player_id or player_id in seen:
            errors.append(f"blank or duplicate playerId: {player_id!r}")
        seen.add(player_id)
        league_one_id = player.get("leagueOnePlayerId", "")
        if league_one_id is None:
            league_one_id = ""
        if not isinstance(league_one_id, str):
            errors.append(f"{player_id}: leagueOnePlayerId must be a string")
            league_one_id = ""
        external_ids = player.get("externalIds")
        if (not isinstance(external_ids, dict) or
                any(not isinstance(key, str) or not isinstance(value, str) for key, value in external_ids.items())):
            errors.append(f"{player_id}: externalIds must map strings to strings")
        elif external_ids.get("leagueone", "") != league_one_id:
            errors.append(f"{player_id}: externalIds.leagueone disagrees with leagueOnePlayerId")
        if league_one_id and league_one_id in seen_league_ids:
            errors.append(f"duplicate leagueOnePlayerId: {league_one_id}")
        if league_one_id:
            seen_league_ids.add(league_one_id)
        for row in player["registrationCategories"]:
            _validate_category(row, player_id, errors)
        if player.get("lifecycleStatus") == "active":
            team_id = str(player.get("currentTeamId", ""))
            if not SAFE_ID_RE.fullmatch(team_id):
                errors.append(f"{player_id}: invalid current team id")
                continue
            definition = {"teamId": team_id, "name": str(player.get("currentTeamName", "")),
                          "division": str(player.get("division", ""))}
            if team_id in teams:
                if teams[team_id]["division"] != definition["division"]:
                    errors.append(f"{player_id}: team division disagrees with the season team definition")
            else:
                teams[team_id] = definition
            grouped.setdefault(team_id, []).append(player)
        else:
            archive.append(player)
    if errors:
        raise ValueError("\n".join(errors))

    files: dict[str, bytes] = {}
    descriptors: list[dict[str, Any]] = []
    for team_id in sorted(teams):
        rows = grouped.get(team_id, [])
        if not rows:
            # An empty team shard keeps the manifest's season roster explicit.
            grouped[team_id] = rows
        payload = {"schemaVersion": 2, "season": season, "teamId": team_id, "players": rows}
        raw_bytes = canonical_json(payload)
        if len(raw_bytes) > MAX_SHARD_BYTES:
            raise ValueError(f"team {team_id} shard exceeds {MAX_SHARD_BYTES} bytes")
        digest = hashlib.sha256(raw_bytes).hexdigest()
        path = f"snapshots/{season}/teams/{team_id}/{digest}.json"
        files[path] = raw_bytes
        descriptors.append({"path": path, "teamId": team_id, "sha256": digest,
                            "byteLength": len(raw_bytes), "playerCount": len(rows)})
    archive_chunks: list[list[dict[str, Any]]] = []
    current_archive_chunk: list[dict[str, Any]] = []
    for player in archive:
        candidate = [*current_archive_chunk, player]
        candidate_bytes = canonical_json({"schemaVersion": 2, "season": season, "players": candidate})
        if len(candidate_bytes) > MAX_SHARD_BYTES and current_archive_chunk:
            archive_chunks.append(current_archive_chunk)
            current_archive_chunk = [player]
            candidate_bytes = canonical_json({"schemaVersion": 2, "season": season, "players": current_archive_chunk})
        else:
            current_archive_chunk = candidate
        if len(candidate_bytes) > MAX_SHARD_BYTES:
            raise ValueError(f"archive record {player.get('playerId')} exceeds {MAX_SHARD_BYTES} bytes")
    if current_archive_chunk:
        archive_chunks.append(current_archive_chunk)
    if len(archive_chunks) > 128:
        raise ValueError("archive requires more than 128 shards")
    for archive_chunk in archive_chunks:
        raw_bytes = canonical_json({"schemaVersion": 2, "season": season, "players": archive_chunk})
        digest = hashlib.sha256(raw_bytes).hexdigest()
        path = f"snapshots/{season}/archive/{digest}.json"
        files[path] = raw_bytes
        descriptors.append({"path": path, "teamId": None, "sha256": digest,
                            "byteLength": len(raw_bytes), "playerCount": len(archive_chunk)})

    supplied_definitions = catalog.get("categoryDefinitions", {})
    legacy_definitions = catalog.get("legacyCategoryCodes", {})
    if not isinstance(supplied_definitions, dict) or not isinstance(legacy_definitions, dict):
        raise ValueError("categoryDefinitions and legacyCategoryCodes must be objects")
    category_seasons = {season}
    observed: dict[str, set[str]] = {}
    for player in players:
        for row in player.get("registrationCategories", []):
            if isinstance(row, dict) and isinstance(row.get("season"), str) and isinstance(row.get("category"), str):
                category_seasons.add(row["season"])
                observed.setdefault(row["season"], set()).add(row["category"])
    category_definitions = {key: sorted(codes) for key, codes in observed.items()}
    for definition_season, codes in supplied_definitions.items():
        if not valid_season(definition_season) or not isinstance(codes, list):
            raise ValueError(f"invalid category definition for {definition_season}")
        category_definitions[definition_season] = codes
        category_seasons.add(definition_season)
    for legacy_season, codes in legacy_definitions.items():
        if not valid_season(legacy_season) or not isinstance(codes, list):
            raise ValueError(f"invalid legacy category definition for {legacy_season}")
        if any(not isinstance(code, str) or not re.fullmatch(r"[A-Z0-9-]{1,24}", code) for code in codes):
            raise ValueError(f"invalid legacy category codes for {legacy_season}")
        if legacy_season in supplied_definitions:
            if set(category_definitions.get(legacy_season, [])) & set(codes):
                raise ValueError(f"legacy categories overlap allowed categories for {legacy_season}")
        else:
            category_definitions[legacy_season] = sorted(observed.get(legacy_season, set()) - set(codes))
    manifest = {
        "formatVersion": FORMAT_VERSION, "schemaVersion": 2, "season": season,
        "revision": revision,
        "updatedAtUtc": updated_at or datetime.now(timezone.utc).replace(microsecond=0).isoformat().replace("+00:00", "Z"),
        "teams": [teams[key] for key in sorted(teams)],
        "categoryDefinitions": category_definitions,
        "legacyCategoryCodes": legacy_definitions,
        "shards": descriptors, "playerCount": len(players),
        "summary": {"activePlayerCount": len(players) - len(archive), "archivePlayerCount": len(archive)},
    }
    validate_release(manifest, files)
    return manifest, files


def validate_release(manifest: dict[str, Any], files: dict[str, bytes]) -> None:
    errors: list[str] = []
    if manifest.get("formatVersion") != FORMAT_VERSION or manifest.get("schemaVersion") != 2:
        errors.append("unsupported manifest/schema version")
    season = manifest.get("season", "")
    if not valid_season(season):
        errors.append("invalid season")
    if not isinstance(manifest.get("revision"), int) or isinstance(manifest.get("revision"), bool) or manifest["revision"] < 1:
        errors.append("invalid revision")
    try:
        parsed_updated = datetime.fromisoformat(str(manifest.get("updatedAtUtc", "")).replace("Z", "+00:00"))
        if parsed_updated.tzinfo is None:
            raise ValueError
    except ValueError:
        errors.append("updatedAtUtc must be an ISO-8601 timestamp with timezone")
    all_definitions = manifest.get("categoryDefinitions")
    if not isinstance(all_definitions, dict) or season not in all_definitions:
        errors.append("missing season category definitions")
        all_definitions = {}
    legacy_definitions = manifest.get("legacyCategoryCodes", {})
    if not isinstance(legacy_definitions, dict):
        errors.append("legacyCategoryCodes must be an object")
        legacy_definitions = {}
    for defined_season, definitions in all_definitions.items():
        valid_codes = isinstance(definitions, list) and bool(definitions) and all(isinstance(code, str) and re.fullmatch(r"[A-Z0-9-]{1,24}", code) for code in definitions)
        if not valid_season(defined_season) or not valid_codes or len(set(definitions)) != len(definitions):
            errors.append(f"invalid category definitions for {defined_season}")
        legacy_codes = legacy_definitions.get(defined_season, [])
        valid_legacy = isinstance(legacy_codes, list) and all(isinstance(code, str) and re.fullmatch(r"[A-Z0-9-]{1,24}", code) for code in legacy_codes)
        if not valid_legacy or (valid_codes and set(definitions) & set(legacy_codes)):
            errors.append(f"invalid or overlapping legacy category codes for {defined_season}")
    teams = manifest.get("teams")
    shards = manifest.get("shards")
    if not isinstance(teams, list) or not isinstance(shards, list):
        raise ValueError("teams and shards must be arrays")
    if len(shards) > 256:
        raise ValueError("release may contain at most 256 shards")
    team_ids = [team.get("teamId") for team in teams if isinstance(team, dict)]
    if (len(team_ids) != len(teams) or any(not isinstance(team_id, str) for team_id in team_ids) or
            len(set(team_ids)) != len(team_ids)):
        errors.append("invalid or duplicate teams")
    for team in teams:
        if not isinstance(team, dict) or not SAFE_ID_RE.fullmatch(str(team.get("teamId", ""))) or not team.get("name") or team.get("division") not in {"DIV1", "DIV2", "DIV3"}:
            errors.append("invalid team definition")
    seen_paths: set[str] = set()
    seen_players: set[str] = set()
    counts = 0
    active_counts = 0
    archive_counts = 0
    shard_teams: set[str] = set()
    total_bytes = 0
    for descriptor in shards:
        if not isinstance(descriptor, dict):
            errors.append("shard descriptor must be an object")
            continue
        path, team_id = descriptor.get("path"), descriptor.get("teamId")
        if not isinstance(path, str):
            errors.append("shard path must be a string")
            continue
        if path in seen_paths:
            errors.append(f"duplicate shard path: {path}")
            continue
        seen_paths.add(path)
        if not (safe_shard_path(path, season, team_id) if team_id is not None else safe_shard_path(path, season)):
            errors.append(f"unsafe shard path: {path}")
            continue
        raw_bytes = files.get(path)
        if raw_bytes is None:
            errors.append(f"missing shard: {path}")
            continue
        if (not isinstance(descriptor.get("byteLength"), int) or isinstance(descriptor.get("byteLength"), bool) or
                not isinstance(descriptor.get("playerCount"), int) or isinstance(descriptor.get("playerCount"), bool) or
                descriptor.get("playerCount", -1) < 0 or len(raw_bytes) != descriptor.get("byteLength") or len(raw_bytes) > MAX_SHARD_BYTES):
            errors.append(f"shard size mismatch: {path}")
            continue
        digest = hashlib.sha256(raw_bytes).hexdigest()
        if not isinstance(descriptor.get("sha256"), str) or digest != descriptor.get("sha256") or PurePosixPath(path).stem != digest:
            errors.append(f"shard SHA-256 mismatch: {path}")
            continue
        try:
            document = json.loads(raw_bytes)
        except (UnicodeDecodeError, json.JSONDecodeError):
            errors.append(f"invalid UTF-8 JSON shard: {path}")
            continue
        if not isinstance(document, dict):
            errors.append(f"shard root must be an object: {path}")
            continue
        expected_team = team_id
        if document.get("schemaVersion") != 2 or document.get("season") != season or document.get("teamId") != expected_team:
            if expected_team is not None or document.get("season") != season or document.get("schemaVersion") != 2:
                errors.append(f"shard generation/team mismatch: {path}")
                continue
        rows = document.get("players")
        if not isinstance(rows, list) or len(rows) != descriptor.get("playerCount"):
            errors.append(f"shard player count mismatch: {path}")
            continue
        for player in rows:
            if not isinstance(player, dict):
                errors.append(f"player record is not an object in {path}")
                continue
            player_id = player.get("playerId")
            if not player_id or player_id in seen_players:
                errors.append(f"blank or duplicate playerId across shards: {player_id!r}")
            else:
                seen_players.add(player_id)
            league_one_id = player.get("leagueOnePlayerId", "")
            if league_one_id is None:
                league_one_id = ""
            if not isinstance(league_one_id, str):
                errors.append(f"{player_id}: leagueOnePlayerId must be a string")
                league_one_id = ""
            external_ids = player.get("externalIds", {})
            if (not isinstance(external_ids, dict) or
                    any(not isinstance(key, str) or not isinstance(value, str) for key, value in external_ids.items())):
                errors.append(f"{player_id}: externalIds must map strings to strings")
            elif external_ids.get("leagueone", "") != league_one_id:
                errors.append(f"{player_id}: externalIds.leagueone disagrees with leagueOnePlayerId")
            if expected_team is not None and (player.get("currentTeamId") != expected_team or player.get("lifecycleStatus", "active") != "active"):
                errors.append(f"player/team lifecycle mismatch in {path}")
            if expected_team is None and player.get("lifecycleStatus", "active") == "active":
                errors.append(f"active player is in archive shard: {player_id}")
            if expected_team is not None:
                team_definition = next((team for team in teams if team.get("teamId") == expected_team), {})
                if player.get("division") != team_definition.get("division"):
                    errors.append(f"player division mismatch for {player_id}")
                active_counts += 1
            else:
                archive_counts += 1
            sources = player.get("sources") or []
            if not sources:
                errors.append(f"{player_id}: missing source metadata")
            for source in sources:
                if (not isinstance(source, dict) or not str(source.get("url", "")).startswith("https://") or
                        not isinstance(source.get("publisher"), str) or not source.get("publisher", "").strip() or
                        not isinstance(source.get("fields"), list) or not source.get("fields") or
                        not all(isinstance(field, str) and field for field in source["fields"])):
                    errors.append(f"{player_id}: invalid source metadata")
                elif any(source.get(field) is not None and not valid_date(source[field]) for field in ("checkedOn", "publishedAt")):
                    errors.append(f"{player_id}: invalid source date")
            category_statuses: dict[tuple[str, str], str] = {}
            for row in player.get("registrationCategories", []) if isinstance(player, dict) else []:
                _validate_category(row, str(player_id), errors)
                if isinstance(row, dict):
                    identity = (row.get("season", ""), row.get("category", ""))
                    previous_status = category_statuses.get(identity)
                    if previous_status is not None and previous_status != row.get("verificationStatus"):
                        errors.append(f"{player_id}: conflicting duplicate category verification states")
                    category_statuses[identity] = row.get("verificationStatus", "")
                legacy_codes = manifest.get("legacyCategoryCodes", {}).get(row.get("season"), []) if isinstance(row, dict) else []
                if isinstance(row, dict) and row.get("category") not in all_definitions.get(row.get("season"), []) and not (
                    row.get("category") in legacy_codes and row.get("verificationStatus") == "conflict"
                ):
                    errors.append(f"category not defined for {row.get('season')}: {row.get('category')}")
        counts += len(rows)
        total_bytes += len(raw_bytes)
        if team_id is not None:
            shard_teams.add(team_id)
    if shard_teams != set(team_ids):
        errors.append("team definitions do not match team shards")
    if counts != manifest.get("playerCount"):
        errors.append("manifest total player count mismatch")
    if total_bytes > MAX_RELEASE_BYTES:
        errors.append("release exceeds maximum aggregate shard size")
    summary = manifest.get("summary", {})
    if (not isinstance(summary, dict) or
            summary.get("activePlayerCount") != active_counts or summary.get("archivePlayerCount") != archive_counts):
        errors.append("manifest lifecycle summary does not match shard data")
    if seen_paths != set(files):
        errors.append("unreferenced shard files are present")
    if errors:
        raise ValueError("\n".join(errors))

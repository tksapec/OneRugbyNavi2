import json
import hashlib
import sys
import subprocess
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "tools"))
from player_data_v2 import build_release, validate_release
from player_data_v2 import valid_season
from update_player_data_v2 import summarize


def player(player_id, team_id="100", category="A-1", lifecycle="active"):
    return {
        "playerId": player_id, "leagueOnePlayerId": player_id, "currentTeamId": team_id,
        "currentTeamName": "Fixture RFC", "division": "DIV1", "nameJa": player_id,
        "sources": [{"publisher": "Fixture", "url": "https://example.test/player", "checkedOn": "2026-01-01", "fields": ["nameJa"]}],
        "registrationCategories": [{"season": "2026-27", "category": category}],
        "lifecycleStatus": lifecycle,
    }


class PlayerDataV2Tests(unittest.TestCase):
    def test_migrate_same_revision_noop_validates_shards_without_mutating_orphans(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            source = root / "catalog.json"
            source.write_text(json.dumps({"season": "2026-27", "players": [player("p1")]}), encoding="utf-8")
            teams = root / "teams.json"
            teams.write_text(json.dumps([{"teamId": "100", "name": "Fixture RFC", "division": "DIV1"}]), encoding="utf-8")
            output = root / "release"
            script = Path(__file__).resolve().parents[1] / "tools" / "migrate_player_catalog_v2.py"

            def migrate(revision="1"):
                return subprocess.run([sys.executable, str(script), "--input", str(source), "--output", str(output),
                                       "--season-teams", str(teams), "--revision", revision], text=True,
                                      capture_output=True, check=False)

            first = migrate()
            self.assertEqual(0, first.returncode, first.stderr)
            manifest = json.loads((output / "manifest.json").read_text(encoding="utf-8"))
            original_manifest = (output / "manifest.json").read_bytes()
            shard = output / manifest["shards"][0]["path"]
            original = shard.read_bytes()
            orphan = output / "orphan.json"
            orphan.write_text("keep", encoding="utf-8")

            no_op = migrate()
            self.assertEqual(0, no_op.returncode, no_op.stderr)
            self.assertEqual(original, shard.read_bytes())
            self.assertEqual(original_manifest, (output / "manifest.json").read_bytes())
            self.assertEqual("keep", orphan.read_text(encoding="utf-8"))

            changed_catalog = {"season": "2026-27", "players": [player("p1")]}
            changed_catalog["players"][0]["nameJa"] = "changed but not revisioned"
            source.write_text(json.dumps(changed_catalog), encoding="utf-8")
            mismatch = migrate()
            self.assertNotEqual(0, mismatch.returncode)
            self.assertIn("Refusing to change manifest content", mismatch.stderr)
            self.assertEqual(original_manifest, (output / "manifest.json").read_bytes())
            self.assertEqual(original, shard.read_bytes())
            source.write_text(json.dumps({"season": "2026-27", "players": [player("p1")]}), encoding="utf-8")

            regression = migrate("0")
            self.assertNotEqual(0, regression.returncode)
            self.assertIn("Refusing to lower the existing distribution revision", regression.stderr)
            self.assertEqual(original_manifest, (output / "manifest.json").read_bytes())

            shard.unlink()
            missing = migrate()
            self.assertNotEqual(0, missing.returncode)
            self.assertIn("missing or changed immutable shard", missing.stderr)
            self.assertFalse(shard.exists())
            self.assertEqual("keep", orphan.read_text(encoding="utf-8"))

            shard.parent.mkdir(parents=True, exist_ok=True)
            shard.write_bytes(original[:-1] + bytes([original[-1] ^ 1]))
            altered = migrate()
            self.assertNotEqual(0, altered.returncode)
            self.assertIn("missing or changed immutable shard", altered.stderr)
            self.assertEqual(original[:-1] + bytes([original[-1] ^ 1]), shard.read_bytes())

            shard.write_bytes(original + b"x")
            wrong_size = migrate()
            self.assertNotEqual(0, wrong_size.returncode)
            self.assertIn("missing or changed immutable shard", wrong_size.stderr)
            self.assertEqual(original + b"x", shard.read_bytes())

    def test_release_validator_rejects_non_object_manifest_cleanly(self):
        with tempfile.TemporaryDirectory() as temp:
            manifest_path = Path(temp) / "manifest.json"
            manifest_path.write_text("[]", encoding="utf-8")
            result = subprocess.run([sys.executable,
                str(Path(__file__).resolve().parents[1] / "tools" / "validate_player_data_v2.py"),
                str(manifest_path)], text=True, capture_output=True, check=False)
            self.assertEqual(1, result.returncode)
            self.assertIn("manifest must be an object", result.stderr)
            self.assertNotIn("Traceback", result.stderr)

    def test_v2_cli_reports_malformed_shard_roots_without_traceback(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            for malformed in ([], None, "scalar", 5):
                with self.subTest(root=malformed):
                    release = root / f"case-{str(malformed).replace(' ', '-')}"
                    release.mkdir()
                    manifest, _ = build_release({"season": "2026-27", "players": [player("p1")]}, 1)
                    descriptor = manifest["shards"][0]
                    raw = json.dumps(malformed, separators=(",", ":")).encode()
                    digest = hashlib.sha256(raw).hexdigest()
                    descriptor["byteLength"] = len(raw)
                    descriptor["sha256"] = digest
                    descriptor["path"] = f"snapshots/2026-27/teams/100/{digest}.json"
                    shard = release / descriptor["path"]
                    shard.parent.mkdir(parents=True, exist_ok=True)
                    shard.write_bytes(raw)
                    manifest_path = release / "manifest.json"
                    manifest_path.write_text(json.dumps(manifest), encoding="utf-8")
                    result = subprocess.run([sys.executable,
                        str(Path(__file__).resolve().parents[1] / "tools" / "validate_player_data_v2.py"),
                        str(manifest_path)], text=True, capture_output=True, check=False)
                    self.assertEqual(1, result.returncode)
                    self.assertIn("INVALID:", result.stderr)
                    self.assertIn(descriptor["path"], result.stderr)
                    self.assertNotIn("Traceback", result.stderr)

    def test_release_validator_rejects_shard_paths_outside_release_root_before_reading(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp) / "release"
            root.mkdir()
            outside = Path(temp) / "outside.json"
            outside.write_text("{}", encoding="utf-8")
            manifest_path = root / "manifest.json"
            manifest_path.write_text(json.dumps({"season": "2026-27", "shards": [
                {"path": "../outside.json", "teamId": "100"}
            ]}), encoding="utf-8")
            result = subprocess.run([sys.executable,
                str(Path(__file__).resolve().parents[1] / "tools" / "validate_player_data_v2.py"),
                str(manifest_path)], text=True, capture_output=True, check=False)
            self.assertEqual(1, result.returncode)
            self.assertIn("unsafe shard path", result.stderr)

    def test_builds_immutable_team_shards_and_preserves_legacy_categories_as_unverified(self):
        manifest, files = build_release({"season": "2026-27", "players": [player("p1"), player("p2")]}, 1,
                                        "2026-12-01T00:00:00Z")
        self.assertEqual(2, manifest["formatVersion"])
        self.assertEqual(1, manifest["revision"])
        self.assertEqual(1, len(manifest["shards"]))
        self.assertIn(manifest["shards"][0]["sha256"], manifest["shards"][0]["path"])
        shard = json.loads(next(iter(files.values())))
        category = shard["players"][0]["registrationCategories"][0]
        self.assertEqual("unverified", category["verificationStatus"])
        self.assertEqual([], category["sources"])

    def test_separates_archive_players_from_current_team_shards(self):
        manifest, files = build_release({"season": "2026-27", "players": [player("p1"), player("old", lifecycle="departed")]}, 2)
        self.assertEqual(2, manifest["playerCount"])
        self.assertEqual(1, manifest["summary"]["archivePlayerCount"])
        self.assertTrue(any("/archive/" in path for path in files))
        validate_release(manifest, files)

    def test_rejects_tampered_or_wrong_generation_shard_without_partial_release(self):
        manifest, files = build_release({"season": "2026-27", "players": [player("p1")]}, 1)
        broken = dict(files)
        path = next(iter(broken))
        broken[path] = broken[path] + b" "
        with self.assertRaisesRegex(ValueError, "size mismatch|SHA-256 mismatch"):
            validate_release(manifest, broken)

    def test_rejects_duplicate_ids_and_unsafe_revision(self):
        with self.assertRaisesRegex(ValueError, "duplicate playerId"):
            build_release({"season": "2026-27", "players": [player("p1"), player("p1")]}, 1)
        with self.assertRaisesRegex(ValueError, "revision"):
            build_release({"season": "2026-27", "players": [player("p1")]}, 0)

    def test_rejects_inconsistent_external_league_one_id(self):
        bad = player("p1")
        bad["externalIds"] = {"leagueone": "different-id"}
        with self.assertRaisesRegex(ValueError, "externalIds.*leagueOnePlayerId"):
            build_release({"season": "2026-27", "players": [bad]}, 1)

    def test_release_validator_rejects_inconsistent_external_league_one_id(self):
        manifest, files = build_release({"season": "2026-27", "players": [player("p1")]}, 1)
        descriptor = dict(manifest["shards"][0])
        path = descriptor["path"]
        shard = json.loads(files[path])
        shard["players"][0]["externalIds"]["leagueone"] = "different-id"
        from player_data_v2 import canonical_json
        import hashlib
        raw = canonical_json(shard)
        digest = hashlib.sha256(raw).hexdigest()
        new_path = path.rsplit("/", 1)[0] + "/" + digest + ".json"
        descriptor.update({"path": new_path, "sha256": digest, "byteLength": len(raw)})
        changed = dict(manifest, shards=[descriptor])
        with self.assertRaisesRegex(ValueError, "externalIds.*leagueOnePlayerId"):
            validate_release(changed, {new_path: raw})

    def test_release_validator_reports_non_object_player_as_invalid_data(self):
        manifest, files = build_release({"season": "2026-27", "players": [player("p1")]}, 1)
        descriptor = dict(manifest["shards"][0])
        shard = json.loads(files[descriptor["path"]])
        shard["players"][0] = []
        from player_data_v2 import canonical_json
        import hashlib
        raw = canonical_json(shard)
        digest = hashlib.sha256(raw).hexdigest()
        new_path = descriptor["path"].rsplit("/", 1)[0] + "/" + digest + ".json"
        descriptor.update({"path": new_path, "sha256": digest, "byteLength": len(raw)})
        changed = dict(manifest, shards=[descriptor])
        with self.assertRaisesRegex(ValueError, "not an object"):
            validate_release(changed, {new_path: raw})

    def test_rejects_conflicting_category_record_shape(self):
        manifest, files = build_release({"season": "2026-27", "players": [player("p1")]}, 1)
        row = json.loads(next(iter(files.values())))
        row["players"][0]["registrationCategories"][0]["verificationStatus"] = "guessed"
        from player_data_v2 import canonical_json
        import hashlib
        new_bytes = canonical_json(row)
        digest = hashlib.sha256(new_bytes).hexdigest()
        old_path = manifest["shards"][0]["path"]
        new_path = old_path.rsplit("/", 1)[0] + "/" + digest + ".json"
        descriptor = dict(manifest["shards"][0], path=new_path, sha256=digest, byteLength=len(new_bytes))
        changed_manifest = dict(manifest, shards=[descriptor])
        with self.assertRaisesRegex(ValueError, "verification status"):
            validate_release(changed_manifest, {new_path: new_bytes})

    def test_accepts_a_future_category_only_when_declared_for_its_season(self):
        catalog = {"season": "2026-27", "players": [player("p1", category="D-1")],
                   "categoryDefinitions": {"2026-27": ["A-1", "A-2", "B", "C", "D-1"]}}
        manifest, files = build_release(catalog, 3, "2026-12-01T00:00:00Z")
        self.assertIn("D-1", manifest["categoryDefinitions"]["2026-27"])
        validate_release(manifest, files)

    def test_rejects_non_contiguous_seasons(self):
        self.assertFalse(valid_season("2026-28"))
        with self.assertRaisesRegex(ValueError, "continuous"):
            build_release({"season": "2026-28", "players": [player("p1")]}, 1)

    def test_diff_summary_detects_move_category_and_verification_changes(self):
        before = [player("p1")]
        after = [player("p1", team_id="200", category="B")]
        after[0]["registrationCategories"][0]["verificationStatus"] = "official"
        self.assertEqual({"added": 0, "removed_or_archived": 0, "moved": 1,
                          "category_changed": 1, "verification_changed": 1}, summarize(before, after, "2026-27"))

    def test_rejects_invalid_calendar_dates_and_reversed_validity(self):
        bad = player("p1")
        bad["registrationCategories"][0].update({"validFrom": "2026-02-30", "validTo": "2026-01-01"})
        with self.assertRaisesRegex(ValueError, "validFrom|validTo"):
            build_release({"season": "2026-27", "players": [bad]}, 1)

    def test_legacy_category_requires_explicit_conflict_state_without_auto_reclassification(self):
        legacy_player = player("p1", category="A")
        legacy_player["registrationCategories"][0]["verificationStatus"] = "conflict"
        catalog = {"season": "2026-27", "players": [legacy_player],
                   "categoryDefinitions": {"2026-27": ["A-1", "A-2", "B", "C"]},
                   "legacyCategoryCodes": {"2026-27": ["A"]}}
        manifest, files = build_release(catalog, 1, "2026-12-01T00:00:00Z")
        validate_release(manifest, files)
        legacy_player["registrationCategories"][0]["verificationStatus"] = "unverified"
        with self.assertRaisesRegex(ValueError, "category not defined"):
            build_release(catalog, 2, "2026-12-02T00:00:00Z")

    def test_local_update_tool_keeps_unchanged_team_shard_and_increments_revision(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            source = root / "source"
            source.mkdir()
            other = player("p2", team_id="200")
            other["currentTeamName"] = "Other RFC"
            other["division"] = "DIV2"
            manifest, files = build_release({"season": "2026-27", "players": [player("p1"), other]}, 4,
                                            "2026-11-30T00:00:00Z")
            for path, raw in files.items():
                destination = source / path
                destination.parent.mkdir(parents=True, exist_ok=True)
                destination.write_bytes(raw)
            (source / "manifest.json").write_text(json.dumps(manifest), encoding="utf-8")
            changed = player("p1")
            changed["nameJa"] = "Updated fixture"
            changed_path = root / "changed.json"
            changed_path.write_text(json.dumps({"season": "2026-27", "teamId": "100", "players": [changed]}), encoding="utf-8")
            output = root / "draft"
            result = subprocess.run([sys.executable, str(Path(__file__).resolve().parents[1] / "tools" / "update_player_data_v2.py"),
                                     "--source", str(source), "--output", str(output), "--changed-shard", str(changed_path)],
                                    text=True, capture_output=True, check=False)
            self.assertEqual(0, result.returncode, result.stderr + result.stdout)
            draft = json.loads((output / "manifest.json").read_text(encoding="utf-8"))
            self.assertEqual(5, draft["revision"])
            original_other = next(item for item in manifest["shards"] if item["teamId"] == "200")
            updated_other = next(item for item in draft["shards"] if item["teamId"] == "200")
            self.assertEqual(original_other["path"], updated_other["path"])
            self.assertEqual((source / original_other["path"]).read_bytes(), (output / updated_other["path"]).read_bytes())


if __name__ == "__main__":
    unittest.main()

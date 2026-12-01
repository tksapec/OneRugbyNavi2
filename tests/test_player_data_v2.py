import json
import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "tools"))
from player_data_v2 import build_release, validate_release


def player(player_id, team_id="100", category="A-1", lifecycle="active"):
    return {
        "playerId": player_id, "leagueOnePlayerId": player_id, "currentTeamId": team_id,
        "currentTeamName": "Fixture RFC", "division": "DIV1", "nameJa": player_id,
        "sources": [{"publisher": "Fixture", "url": "https://example.test/player", "checkedOn": "2026-01-01", "fields": ["nameJa"]}],
        "registrationCategories": [{"season": "2026-27", "category": category}],
        "lifecycleStatus": lifecycle,
    }


class PlayerDataV2Tests(unittest.TestCase):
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


if __name__ == "__main__":
    unittest.main()

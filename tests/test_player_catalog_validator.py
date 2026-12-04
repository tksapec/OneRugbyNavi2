import copy
import json
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


class PlayerCatalogValidatorCliTests(unittest.TestCase):
    def test_malformed_registration_category_shapes_are_diagnostics_without_traceback(self):
        catalog_path = ROOT / "Resources" / "Raw" / "league-one-players-2026-27.json"
        template = json.loads(catalog_path.read_text(encoding="utf-8"))["players"][0]
        script = ROOT / "tools" / "validate_player_catalog.py"
        cases = [(5, "must be an array"), ([None], "registrationCategories[0] must be an object"),
                 (["A"], "registrationCategories[0] must be an object")]
        with tempfile.TemporaryDirectory() as temp:
            for malformed, diagnostic in cases:
                with self.subTest(malformed=malformed):
                    player = copy.deepcopy(template)
                    player["registrationCategories"] = malformed
                    path = Path(temp) / f"catalog-{len(str(malformed))}.json"
                    path.write_text(json.dumps({"schemaVersion": 1, "season": "2026-27", "players": [player]}), encoding="utf-8")
                    result = subprocess.run([sys.executable, str(script), str(path)], text=True, capture_output=True, check=False)
                    self.assertNotEqual(0, result.returncode)
                    output = result.stderr + result.stdout
                    self.assertIn(diagnostic, output)
                    self.assertIn(str(player["nameJa"]), output)
                    self.assertNotIn("Traceback", output)


if __name__ == "__main__":
    unittest.main()

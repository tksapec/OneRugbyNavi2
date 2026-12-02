# Batch 17 coverage・全テスト

最終コード/test SHA `fe69c3fc90e510a39152ef7bc4becf4c113e59a7`の隔離clean worktreeでcoverage付きC# suiteを実行。

- C#: 431 passed / 0 failed / 0 skipped（基準Batch16の422件から9件追加）。revision 11 candidate integration testを有効化。
- Core: line 93.0%、branch 78.1%。
- Infrastructure: line 79.8%、branch 62.7%。
- 合算: line 84.9%、branch 70.0%。
- Python unittest: 26 passed。
- revision 11 Python release validator: valid、2026-27、1,451 players、27 teams/shards。C# `Candidate_player_data_passes_the_production_distribution_validator`もsuite内で成功。
- coverage XMLは`/tmp/onerugby-batch17-coverage.xml`に保存。計測ファイルはGitに追加していない。

coverage値は参考記録であり、率の達成を目的とした追加実装はしていない。

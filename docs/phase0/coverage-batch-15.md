# Batch 15 異常系・coverage記録

## 集計

Batch15 full C# coverage run（revision11候補manifest指定）: **422 passed / 0 failed / 0 skipped**。

| Module | Line | Branch |
|---|---:|---:|
| Core | 93.0% | 78.1% |
| Infrastructure | 79.2% | 61.9% |
| 合算 | 84.6% | 69.7% |

このfull runは最終のDBテスト assertion 調整より前に実行された。再開後の実行環境には.NET SDKがなく、最終変更後のdotnet testは`dotnet: command not found`で実行不能だった。coverage値を最終ソースの再検証済み数値として扱わない。

## 追加したデータ保全証拠

- `LeagueOneDatabaseConcurrencyTests`: 初回seed不正、backup途中copy failure、破壊的replace failure + restore failure、次instanceによるbackup復旧、複数version更新とbackup一意性を隔離rootの実SQLiteファイルで確認するケースを追加。
- 置換前後の実DB SHA/probe/version、backupの存在と復旧可能性を確認。schedule cache markerと既存ユーザー予定fixtureも保持されることをassert。
- 以前のBatch14 `Invalid_replacement_seed_preserves_user_data_and_allows_safe_retry` を再利用し、不正seed後の既存DB保持とretryを確認。
- Batch15の差分を含まない実行記録ではLeagueOneDatabaseConcurrencyTestsが9/9通過。最終のmarker/journal assertions追加後は環境上再実行不能だった点を明示する。

## 他の重要異常系

- `ScheduleSqliteRepositoryTests.Malformed_snapshot_count_is_classified_without_erasing_snapshot_or_attendance_data`: 実行済み1/1。部分/破損分類、既存payload保持、seat/note保持、retry後の正常データ確認。
- `TeamCatalogFetcherConcurrencyTests`および`TeamIndexParserTests`: 実行済み25/25。外部redirect/HTTP downgrade拒否、同origin相対redirect許可、cache fallback保持、悪意あるlogo非永続化、不正source URI拒否。
- `TeamCatalogParser`の本番呼出箇所は確認されず、製品経路に関係しないため改修していない。

Coverage率の目標達成だけを目的とした追加作業は行っていない。

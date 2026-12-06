# Batch 12 C# coverageと異常系テスト

対象: .NET 11 Core + Infrastructure。`tools/cloud/coverage-maui11.sh`のCobertura出力を利用。UI/Maui画面とPythonツールは集計対象外。

| 対象 | Batch 11 line / branch | Batch 12 line / branch |
|---|---:|---:|
| Core | 93.2% / 78.2% | 93.2% / 78.2% |
| Infrastructure | 78.2% / 60.9% | 78.6% / 61.5% |
| 合算 | 84.3% / 69.4% | 84.4% / 69.6% |

全C# suiteは406 unique tests: 406 passed / 0 failed / 0 skipped。revision 11候補manifestを指定し、本番配信validatorをsuite内で実行した。

## Batch 12の異常系・回帰確認

- v2 shard cache budgetの1世代更新あたりの走査が1回であること、2回目更新でcurrent/previous envelopeがともに保護集合へ入ることをテスト。active currentが参照するoversized shard置換、破損currentからprevious復旧、tampered shard時に旧generation保持、revision rollback拒否、共有更新も引き続き通過。
- migration経路でSQLite失敗・不正JSON・旧cache保持、idempotent `INSERT OR IGNORE`、同期済みSQLite優先、attendance plan独立保持の既存テストを実施。seat/noteを含むplanは性能ハーネスでも各migration後に確認。
- 3件以上が同じfixture条件に重なる曖昧データは自動統合せず保持するテストを追加。既存のreschedule、異なる公式ID、partial fetch等のScheduleParser/Repository testsを再実行。

## 残る低coverage分岐

Infrastructureは目安70% branchに未達。低coverageでデータ品質/復旧判断に影響する主な候補:

| Source | line / branch | 残る確認候補 |
|---|---:|---|
| `LeagueOneDatabase` class (`LeagueOneDatabase.cs`) | 57.4% / 18.8% | seed DBの比較/破損再配置、rollback失敗、異なるversion・manifest異常の追加シナリオ |
| `ScheduleFetcher` class (`ScheduleFetcher.cs`) | 60.4% / 61.3% | HTML構造変化、曖昧な試合重複、結果/詳細の各種異常応答 |
| `ScheduleCacheStore` class (`ScheduleCacheStore.cs`) | 66.7% / 47.1% | 複数legacy fileの混在、予算超過、directory/DB権限異常 |
| `TeamCatalogParser` class (`TeamCatalogParser.cs`) | 63.4% / 47.0% | 不正source URI、section/fallback混在、壊れたlogo href |
| `PlayerCatalogDistributionService` class | 85.7% / 57.1% | envelope size/hash不一致、cache削除拒否、update deadline/HTTP timeout |
| `ScheduleSqliteRepository` class | 95.5% / 69.4% | schema migration rollback、行読込時の破損値/DB I/O failure |

数値改善だけのテスト追加は行わず、高影響分岐へ限定する。root権限のCloud環境ではOSファイル削除拒否の確実な再現ができず、予算減算をdelete成功後に移すコードをレビューしたが、失敗delete専用テストは未追加。

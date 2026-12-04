# Batch 18 検証・監査台帳

- 固定branch/HEAD/statusと指示書remote SHAを確認。対象HEADのworkflow一覧は空。
- `tools/cloud/doctor-maui11.sh`: exit 0。
- 全suite、revision11 validator、analyzer、NuGet scan、実機検証は未実施。Batch17の既往証拠を今回の検証として扱わない。
- 独立担当1名はSQLite・選手配信の一部を静的確認、試験未実施。2候補を主担当が関連コードで照合。全範囲監査は未完了。

## r2 checkpoint 1

- 固定treeと台帳: 368件、path重複0、blob不一致0。指示書remote SHA一致。
- C02独立レビュー: 対象サービス695行を確認。前回の3世代合計に関する表現を修正。合成fixture未実施。
- 対象テスト/全suite/validator/analyzer/NuGet/実機は今回未実施。続きはScheduleSqliteRepository.cs全行およびC01の隔離再現から。

## r2 checkpoint 2

Python sqlite3 memory DBの複合PRIMARY KEY重複でIntegrityError、rollback後に旧snapshotとattendance保持を確認（exit 0）。製品Repositoryコードを呼び出した実証ではない。全suite等は未実施。

## 継続 checkpoint 3

`dotnet test tests/OneRugbyNavi2.Core.Tests/OneRugbyNavi2.Core.Tests.csproj --no-restore --filter FullyQualifiedName~Fixture_insert_failure_rolls_back_snapshot_and_preserves_previous_data`: exit 0、1成功/0失敗/0 skip。現行テストは同じIDの2行を直接Repositoryに渡す。Fetch・UI・複数カテゴリ・観戦予定はこの試験の対象外。全suite/validator/analyzer/NuGetは未実施。

## 継続 checkpoint 4

固定SHAの一時worktreeで合成年間表3行→製品parser→merge→SQLite Repositoryを使う一時xUnit試験を実行。1成功/0失敗/0 skip、2カテゴリ旧snapshotと予定seat/note保持をassert。試験・worktreeは除去。独立担当はPlayersPage.cs全行を読みC05を報告、実機試験未実施。全suite/analyzer/validator等は未実施。

## 継続 checkpoint 12

- Manifest/project format: project/Android/Windows XML 10件、Apple plist 3件、global.json 1件がすべてparse成功。
- Android backup設定: database domainおよび schedule-user-v1.db と WAL/SHM/journalをcloud backupとdevice transfer双方から除外する規則を読取確認。manifest test suiteは未実行。
- iOS privacy manifest欠落候補C06を確認。現在のtargetはAndroidのみ。Apple validator/iOS package検証は未実施。
- 全suiteと各platform実機確認は未実施。

## 継続 checkpoint 13

- テスト20ファイルを全行レビュー。今回のsuite実行はなし。
- `ScheduleCacheStoreTests` は一時rootを作るがclass/assembly teardownがなく、テスト終了後の残留を静的に確認。実行前後のTEMP diffによる再現確認は未実施（C07）。

- 継続 checkpoint 14: player catalog distribution/update、Schedule SQLite repository、Pythonデータ工具テストを全行確認。candidate revision 11 integration testを含むが、suiteは未実行。
- C07根拠をTeamCatalogFetcherConcurrencyTestsにも拡張（共通AppDataDirectory配下のcache残留可能性）。
- 台帳: 368ファイル、実読完了142、未確認226。

- 継続 checkpoint 15: 性能計測ツール416行を実読。例外注入の残留再現は未実施（C08は静的制御フロー）。
- 台帳: 368ファイル、実読完了143、未確認225。

- 継続 checkpoint 16: Python v2 validatorの合成不正shard root `[]` で `AttributeError` が漏れることを関数レベルで再現。CLI tracebackなし動作は未修正のため未検証。
- maintenance/network toolsは静的読取のみ、外部アクセスなし。
- 台帳: 368ファイル、実読完了155、未確認213。

- 継続 checkpoint 17: `validate_player_catalog.validate()` へnested null rowを渡してAttributeErrorを再現（C10）。v1→v2 migration toolをTEMP出力で2回実行し、shard削除後も同revision再実行がexit 0で欠損が残ることを確認（C11）。
- 台帳: 368ファイル、実読完了165、未確認203。

## 継続 checkpoint 18 — 履歴仕様・性能/license artifact

- Batch 01–17各記録、root仕様書、Phase 0引継ぎ、revision11 review、license/coverage/performance/APK資料を固定対象treeの履歴文書として確認。root仕様は旧章とcurrent-specification.mdの優先関係を明記。
- APK SBOM各34 entry、NuGet audit 123 records、Batch11 inventory 319 path、各performance CSV/JSON 14ファイルを全件parse。performance JSONのp50/p95はsampleから再計算一致、JSON/CSV要約も一致。
- 例外として、SQLite migration byte summaryとdetailが全7 JSONで不一致（100 rows 177,160 vs 173,040、1,000 rows 4,707,312 vs 0）。C12を測定資料の確定不整合として記録。時間/割当値のサンプル整合は維持。
- 台帳は368 rows、実読完了346、未確認22、途中4。残る22ファイルはSuperpowers plans/specs/reports。製品コード/テスト/設定変更なし。


## 継続 checkpoint 19 — 全368ファイルの監査完了

- 固定対象SHA `6daf044a439bb0de7ba98b09372bed34c3d02e0d` の台帳368 pathをすべて実読完了へ更新。状態集計は実読完了368、途中0、未確認0。
- 最終22件（Superpowers plans 12、specs 8、reports 2）は本文全体と後日付scope update/後続報告を確認。履歴手順に含まれるmain/実装等の指示は現在の作業権限に適用していない。
- 追加テスト、全suite、catalog validator、静的analyzer、NuGet audit、Android実機検証は今回実行していない。過去記録の成功値を今回の検証として扱っていない。既に個別記録したC01/C09-C12等の再現証拠は記録時点の限定条件を維持。
- 製品ソース、テスト、設定、選手データは未変更。更新対象は監査記録4ファイルのみ。GitHub Actionsは起動していない。

# OneRugbyNavi2 統合バッチ15 — 残存重要異常系の限定検証・Cloud最終判定

2026-12-02
開始: codex-work/batch-14 / 060e0cdb20aae84ccadf10969765ed20e71d6409
保存: codex-work/batch-15
main基準: ef71554180084bbbecc5575c14581e7a434b8f1c
選手データ候補（読取専用）: 55949e0b6ac47d35fecfc2286908eed0f1d4d57c (revision 11)

## 0. 方針
Batch14を承認する。既存の重要異常系試験・レビューを再利用し、今回の範囲を残る具体的リスクの検証・必要最小限の修正・Cloud終了判定に限定する。coverage70%/75%、同期割当30%削減、完全SBOMは参考目標・残件であり、これらのみを理由に追加最適化・再設計・調査を反復しない。新機能、UI刷新、依存更新、選手事実の編集、正式データ反映は対象外。
開始時status/HEAD/branch/origin、AGENTS.md、ユーザー指示を確認。既存作業を破棄しない。docs/phase0/batch-14.md、coverage-batch-14.md、cloud-completion-assessment.md、local-codex-handover.md、current-specification.md、performance-batch-14.md、apk-artifact-license-batch-14.md、既往レビュー台帳を参照する。
原則GPT-6 Luna・軽。必要時のみ同一モデル内で推論強度を上げる。上位モデルへの変更は明示許可、GPT-6.1 Terraを超えるモデルはユーザー明示指定時のみ。実行設定が確認できない場合は推測せず報告。サブエージェント原則なし。利用量を抑え、必要な検証を省略しない。

## A. LeagueOneDatabaseの置換時保全（最優先）
ChatGPTがBatch14のソース（Infrastructure/OneRugbyNavi2.Infrastructure/LeagueOneDatabase.cs、ReplaceDatabase、InitializeAsync、IsSeedNewer、EnsureCacheAsync）を確認した。現行ReplaceDatabaseは秒単位のbackupPathへFile.Copy(overwrite:true)、旧DBをFile.Delete、新seedをFile.Move、失敗時に旧DB不存在かつbackup存在ならFile.Copyで復元する。置換と復元の連続失敗、削除後のプロセス中断、再起動時のDB不存在、同一秒のbackup上書き、初回seed不正等には具体的な確認余地がある。現時点で製品のデータ消失を再現したとは扱わない。
最初にDBの用途・所有範囲を調べる。leagueone.db、日程SQLite、観戦予定ユーザーSQLiteを混同しない。既存データの由来、DB接続/排他/WAL・SHM、backupとmarker、初回生成/更新/復旧の契約を把握。実データを使わず隔離temp fixtureで以下を検証する。
- backup失敗、置換rename/move失敗、旧DB削除直後の中断相当、復元失敗と次回InitializeAsync/新instanceによる再試行。実ファイルのhash・version・probe row、backupの存在と回復可能性、例外・markerを確認。
- 初回DB不存在時の壊れたseed、異なるversionの正常seed、同一時刻の置換再試行、既存DB破損時の正常seed復旧。既存のBatch14 seed不正試験は再利用。
- SQLiteのWAL/接続・同一filesystem上の置換方式を調べ、実装が保証できる原子性の範囲とプロセス中断/電源断/Android filesystem固有の未確認を区別。コピー途中の不完全backupを正当なDBとして扱わない。
- root環境でも再現可能な最小限の内部I/O seam、fault injection等を検討。実filesystem/DBを利用し、テストだけの成功を作らない。旧ファイルを先に削除せず置換できる方法、正常backupの上書き防止、復旧可能な状態保持など、再現した問題に対し必要最小限で堅牢な修正を検討。API/Android互換性と既存契約を維持。OSが書込み不能の場合に常に復元できると保証しない。復旧不能な場合に旧backupを消去せず明示的に失敗させることを確認。
実際の観戦予定・favorite・seat/noteを保存する別DBの変更は不要。関連回帰で保全を確認し、ユーザーDBの消失が起きたと誤報しない。大規模ストレージ再設計は独断で行わない。再現・根拠→修正→回帰の順で実施。

## B. 追加の限定異常系
1. ScheduleSqliteRepository: 任意のSQLite破損値という漠然とした目標を追わず、現行schema/読み込みコードから現実的な不正値・欠損・型不一致を選定し、隔離fixtureで読み込み失敗・既存snapshot/観戦予定保持・再試行を確認。自動消去、誤った正常扱い、誤統合を防ぐ。既存transaction rollback/legacy migration testsを再利用。全値fuzzは必須でない。
2. TeamCatalogParser / TeamIndexParser / TeamCatalogFetcher / BoundedHttpContent: 実際の呼出経路とURI検証の責務を確認してから、不正source URI、非許可scheme/host、悪意あるlogo href、redirect（相対・外部host・HTTP downgrade等）を固定HTMLとfake HTTP handlerで検証。実際に利用されないparserを理由なく改修しない。許可される正規URL/相対URL・既存の旧cache保持/partial/空状態も回帰確認。redirect制御は実際にリクエストする境界で確認し、parser単体だけで安全性を断定しない。現行の公式サイト・配信契約を維持、外部通信を不要に増やさない。
上記の問題が既存試験で十分に証明されていればテスト名/条件/実測を記録し重複を避ける。不具合の確認なしに変更しない。OS固有の再現不能項目は代替証拠・ローカルでの具体的確認方法を示す。

## C. Cloud作業の終了基準
今回のA/Bについて、検証済み/問題修正済み/既存証拠で十分/環境制約/未解決高リスクを区別し、テスト名と再現条件、期待値と実測、保全結果、残件の優先度・受入条件を記録。
性能: Batch14同一コード反復でone-shard約5%変動、all/oversizedほぼ同値。安全性を損ねる性能改善・新しい永続化方式は実施しない。性能関連コードを変更しない場合、既存測定記録を再利用する。A/B修正が起動・同期・DB性能経路に影響する場合のみ対象の固定入力回帰測定を実施し、必要なら全ハーネスを再測定。実端末peak RAM/GC/起動/frameはローカルへ。
SBOM: Batch13/14の34 artifact・123 NuGet metadata・NOTICEを再利用。runtime native6件/DEX2件/assembly storeの厳密帰属は追加根拠がない限り保留。APKが変化した場合は静的検査、収録依存・noticeの変更範囲を照合し、旧APKのhashを流用しない。完全SBOMと断言しない。
coverage: Infrastructure70%、合算75%を参考値として記録し、未達自体をCloud blockerにしない。重要な未確認分岐に具体的根拠がある場合のみ優先する。
cloud-completion-assessment.mdとlocal-codex-handover.mdを更新。Cloudで解消可能な重大問題がある場合は実際の再現証拠と次の受入条件を記録し、単なる数値未達や同じ残件の列挙と区別。API24/代表端末、画面・font scale・TalkBack、offline・同期・resume、旧版更新・backup/restore、端末固有filesystem/WAL、起動/scroll/frame/GC/peak RAM、正式署名・権利確認・選手事実反映の担当/手順/受入条件を明記。Cloud終了可否は根拠を示して提案し、ChatGPT/ユーザーが最終判定する。ローカル移行はまだ実施しない。

## D. 検証・記録
変更範囲レビュー、対象テスト、全C# coverage（revision11候補あり）、Python全件、revision11 Python/C# validators、Android Debug/Release、NuGet直接/間接脆弱性、APK manifest/API/ABI/権限/署名/hash/size/notice、diff check。全C#とcoverageを重複実行しない。Batch14基準413 C#、26 Python+7 subtests、Core93.0/78.1%、Infrastructure78.5/61.5%、合算84.3/69.5%、warning/error0、APK32,588,202 bytes。Cloud Debug署名は配布用でない。
.NET11/MAUI11、min API24、target API37、arm64-v8a/x86_64、application ID、配信URL、データ互換性、署名設定・権限・backup除外を維持。選手データrevision11候補は検証専用で製品にコピーしない。
docs/phase0/batch-15.md、coverage-batch-15.md、cloud-completion-assessment.md、local-codex-handover.md、current-specification.md、関連レビュー台帳・残件資料を必要範囲で更新。性能/APKは測定・変更があった場合に証拠を追加し、既存記録を再利用できる場合は参照する。未実施検証は未実施と明記。秘密・鍵・個人データ・APK・候補player-dataはcommitしない。

## E. Gitと報告
本指示をユーザーが渡した場合、開始SHAを祖先とするcodex-work/batch-15への通常commit/pushのみ許可。同名branchがある場合履歴保護。main、過去branch、codex-instructions、選手データbranch変更、force push、merge、PR、release、GitHub Actions起動、APK外部送信禁止。workflow等でpushがActions起動を招く場合は保留し報告。git diff --check、staged check、push後remote SHA一致、main/選手データbranch不変、clean確認。
日本語でA/Bの具体的再現・保全証拠と修正、テスト・coverage、ビルド/APK、性能/SBOMの再利用・未確認、Cloud終了可否と分類別残件、SHA/push、モデル設定確認可否を報告。重要な新規リスクがない場合は追加Batchを自動開始せず停止。ローカル移行/main統合は独断で行わない。

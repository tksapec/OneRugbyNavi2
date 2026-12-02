# OneRugbyNavi2 統合バッチ13 — 残存性能課題・重要異常系・Cloud完了判定

2026-12-02
開始: codex-work/batch-12 / 35bab564116261b79a133d85e59097deb9a3f791
保存: codex-work/batch-13
main基準: ef71554180084bbbecc5575c14581e7a434b8f1c
選手データ候補（読取専用）: 55949e0b6ac47d35fecfc2286908eed0f1d4d57c (revision 11)

## 0. 方針・開始確認
Cloudで可能な重要作業を完了してからローカルCodexへ引き継ぐ。Batch12で全27shard更新・SQLite移行の大幅な効率改善を確認したが、initialの割当悪化、one-shard/no-change/復旧の残存コスト、重要異常系、APK実収録物の依存対応が残る。既往Batch1～12のレビュー・測定・仕様・ライセンス記録は再利用し、無関係な再調査、全書換え、新機能追加、不要な反復ビルドを避ける。
原則GPT-6 Luna・軽。必要時のみ同一モデル内で推論強度を上げ、上位モデルは明示許可。GPT-6.1 Terraを超えるモデルはユーザー明示指定時のみ。確認できない設定は推測せず報告。サブエージェントは原則使用しない。
開始時にstatus/HEAD/branch/origin、AGENTS.mdとユーザー指示を確認。既存作業を破棄しない。docs/codex/batch-12.md（codex-instructions、読み取り専用）、docs/phase0/batch-12.md、performance-batch-12.md/json/csvとbaseline、coverage-batch-12.md、apk-artifact-license-batch-12.md、apk-artifact-sbom-batch-12.csv、current-specification.md、既存レビュー台帳・残件管理・docs/player-data-maintenance.mdを参照。アプリID、MAUI11/.NET11、minSdk24、targetSdk37、arm64-v8a/x86_64、保存データ、配信URL、署名設定、権限除去・backup除外を維持。選手の事実編集・正式公開はChatGPT担当。実機・正式署名・配布・main統合は別工程。

## A. v2同期の残存性能（最優先）
Batch12のRelease実測基準（p50 ms / 累積managed allocation bytes）:
- initial: 284.237 / 185,007,754（Batch11同条件再測定225.834 / 148,231,395、割当+24.8%）
- no-change: 75.812 / 52,594,088
- one shard changed: 389.158 / 305,873,992
- all27 changed: 441.766 / 329,574,323（Batch12内baseline比割当-72.8%、時間-53.8%）
- oversized recovery: 391.158 / 305,736,003
- legacy migration 1000: 155.733 / 71,566,307
同一SDK11.0.100、Debian13 x86_64 2vCPU相当、GC、Release、warmup3、通常10回/v2 5回、同一入力・revision・handler・計測区間で変更前baselineを再測定。環境が異なれば差を記録し同一環境内比較を主とする。入力準備/assertionと測定区間を区別。GC.GetTotalAllocatedBytesは累積managed allocationでピークheap/RAMではない。
initialの悪化が再現するか確認し、cache budget初期化、envelope読込・JSON parse/serialize、世代情報、検証経路をステージ別計測で切り分ける。one-shard/oversized/no-changeの全世代検証と重複処理を区別し、必要検証を省かず安全な再利用を検討。dotnet-trace等の利用可能な公式ツール、既存ハーネス/カウンタで根拠を取得。測定ツールの導入が困難なら制約を記録し、推測だけで修正しない。
参考目標（必須保証値ではない）: initialを148,231,395 bytes以下へ、one-shard/oversized allocationをBatch12比30%以上削減。no-changeは安全な重複削減がある場合に改善。全27shard/SQLite移行の改善を維持し、劣化を隠さない。p50/p95、allocation、HTTP要求/bytes、読込回数/bytes、JSON解析回数、取得可能なGC指標、反復・条件を記録。
revision rollback禁止、同一revision異内容拒否、hash/UTF-8/size/manifest/ID/category/source検査、active/previous保護、原子的世代切替、旧データ保持、破損復旧、容量制限、4並列・45秒deadline、キャンセル、旧形式互換を維持。予算減算は実削除成功後。必要な回帰テストを追加。正式選手データや配信先は変更しない。

## B. Infrastructure重要異常系
Batch12 Core line/branch 93.2/78.2%、Infrastructure 78.6/61.5%、合算84.4/69.6%。参考目標Infra branch70%、合算75%。数値だけを目的としたテストは禁止。
優先候補（既存テストと重複させない）:
- LeagueOneDatabase（branch18.8%）：seed破損・再配置、異なるversion/manifest、初期化競合・失敗後再試行、旧DB保持、rollback。
- PlayerCatalogDistributionService（57.1%）：envelope size/hash不一致、delete-denied、容量上限、期限・HTTP timeout・cancel、進行中世代とactive/previous、並行更新・破損置換。
- ScheduleCacheStore（47.1%）/ScheduleSqliteRepository（69.4%）：legacy混在、破損JSON/DB値、I/O/移行失敗、rollback、容量、公式ID・得点ペア、観戦予定seat/note保持。
- TeamCatalogParser（47.0%）/ScheduleFetcher（61.3%）：不正source URI/redirect/logo href、section/fallback、HTML変化、空・部分取得、曖昧fixture、異なる公式ID、延期/中止/順延/取消、未来季。
root環境でdelete-denied等を確実に再現できない場合、最小限のI/O seam/fault injectionを検討。過大なテスト専用設計変更は避ける。失敗後状態、再試行、データ保全を検証。未達時は高リスク未網羅分岐、低リスク、環境固有の分岐と残りの根拠を分離。既存coverage-maui11.shのmodule集計を使用、UI/Python対象外。

## C. APK artifact SBOM・NOTICE
Batch11の123 NuGet metadata、Batch12の34 library/notice/font/software entriesの証拠を再利用。runtime native library18件、DEX2件、managed assembly storeの個別assembly、runtime packs、JAR/AAR→DEXの出自をobj/project.assets.json、解決済みNuGet assets、MSBuild項目、ビルド中間生成物、利用可能な公式APK/assembly store/SBOMツールで対応付け。ファイル名だけで確定しない。artifact単位の厳密同定、runtime family、aggregate、未同定を区別し、根拠・制約を記録。test/build専用依存は配布物と区別。必要なLICENSE/NOTICE/著作権表示をupstream/資産/APKと照合し不足があれば最小修正。SPDX/CycloneDXは既存ツールで安全に生成できる場合に検討、無理なら追跡可能なCSV/JSON。完全SBOMと断言しない。画像/ロゴの出典・利用条件・許諾不明を整理し、無断公開・削除・置換しない。法務・配布判断はユーザー担当。

## D. Cloud完了条件・ローカル引継ぎ準備
Batch1～13の指示書・実施記録・現行仕様・レビュー台帳を照合し、未確認/部分対応/未完了を整理。既往の確認済み項目の全面再レビューは不要。
残件を(1)Cloudで対応可能な重要課題、(2)低優先改善候補、(3)Cloud環境制約、(4)実機/ローカル必須、(5)ユーザー法務・権利・正式署名/配布、(6)ChatGPT選手事実/正式反映に分類。(1)はBatch13で可能な限り対応し、未完了なら具体的な根拠・受入条件を示す。(2)は効果・費用・変更リスクで判断。無制限なカバレッジ追求や微小最適化は不要。Cloud完了判断を実機未確認と混同しない。
引継ぎにはAndroid7/API24、代表的OS、主要画面/遷移、サイズ/文字拡大、TalkBack、起動/scroll/frame/メモリ/GC、同期UI応答、offline、background/resume、backup/restore、旧版更新・本番署名を含め、環境・操作・期待結果・証拠・受入条件を明記。ローカル移行の決定はChatGPT/ユーザー。現時点では移行しない。

## E. 最終検証・管理資料
変更箇所の原因調査→再現テスト→最小修正→対象テスト→レビュー→最終回帰。C#全件/coverage（revision11候補あり）、Python全件、revision11 Python/C# validator、Release benchmark同条件前後、Android Debug/Release、NuGet直接/間接脆弱性、APK manifest/API/ABI/permissions/署名/サイズ/hash/notice、diff check。全件テストとcoverageの重複実行を避ける。Batch12基準406 C#/26 Python、warning/error0、APK31,904,036 bytes、Cloud Debug certificate（公開用ではない）。既存の製品データを候補データで置き換えない。実施できない検証は未実施と明記。
docs/phase0/batch-13.md、performance-batch-13.md/json/csvとbaseline json/csv、coverage-batch-13.md、apk-artifact-license-batch-13.md、apk-artifact-sbom-batch-13.csv、cloud-completion-assessment.md、local-codex-handover.md、現行仕様・レビュー台帳・残件資料を必要範囲で更新。現行仕様・過去判断・将来案を区別。秘密/個人データ/鍵/APK/candidate player-dataはcommitしない。

## F. Git操作と報告
ユーザーが本指示を渡した場合、開始SHAを祖先とするcodex-work/batch-13への通常commit/pushのみ許可。同名branchがあれば履歴保護。main、過去branch、codex-instructions、player-data-review、正式player-dataへの変更、force push、merge、PR、release、GitHub Actions起動、APK送信/公開を禁止。workflowの存在等によりpushでActionsが起動する可能性があればpushを保留し報告。git diff --check、git diff --cached --check、push後remote SHA、main/データbranch不変、clean確認。
日本語で原因と証拠、修正、全測定前後と未改善/悪化、テスト/coverage、レビュー、ビルド/APK、SBOM同定数と未同定、分類別残件、Cloud完了可否の根拠、SHA/push結果、モデル/推論強度確認可否を報告。完了後停止し、ChatGPTの判定を待つ。main統合・ローカル移行は独自判断で行わない。

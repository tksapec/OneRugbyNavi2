# OneRugbyNavi2 統合バッチ12 — 実測に基づくメモリ効率改善・Cloud残存品質検証

2026-12-02
開始: codex-work/batch-11 / 2e85c0628f55153200e4f898fc96481e1334f28d
保存: codex-work/batch-12
main基準: ef71554180084bbbecc5575c14581e7a434b8f1c
選手データ候補（読取専用）: 55949e0b6ac47d35fecfc2286908eed0f1d4d57c (revision 11)

## 0. 方針
Cloudで可能な作業を完了してからローカルCodexへ引き継ぐ。Batch11で全19ケースの定量測定ができたため、今回は測定で判明した過大な累積GC割当量の原因特定・修正を最優先とする。既存の全コードレビュー、53 Markdown分類、現行仕様、123 NuGet license metadata確認は記録を再利用。必要な変更範囲だけ再レビューし、無関係な全書換えや新機能追加はしない。
原則GPT-6 Luna・軽。必要時のみ同一モデル内で推論強度を上げ、上位モデルは明示許可。開始時status/HEAD/branch/origin、AGENTS.mdとユーザー指示を確認。既存作業を破棄しない。サブエージェント・不要な再調査・反復全体ビルドを抑制。docs/phase0/batch-11.md、performance-batch-11.md/json/csv、coverage-batch-11.md、license-audit-batch-11.md/csv、current-specification.md、レビュー台帳、docs/player-data-maintenance.mdを確認。アプリID、MAUI11/.NET11、minSdk24、targetSdk37、ABI、保存データ、配信URL、既存署名設定を維持。選手事実の編集・正式公開はChatGPT担当。実機・正式署名・配布・main統合・通知は別工程。

## A. 性能問題の原因切り分け（最優先）
Batch11 Release性能ハーネス（Debian13 x86_64 2vCPU、SDK11.0.100、warmup3、通常10回/v2 5回）基準:
- v2 initial: p50 255.809ms、allocation 180,935,392 bytes、応答3,298,072 bytes
- no-change: 69.684ms、52,594,010 bytes、応答8,886 bytes
- one shard changed: 516.992ms、305,855,139 bytes、応答184,252 bytes
- all27 changed: 996.840ms、1,210,743,477 bytes、応答3,782,429 bytes
- oversized recovery: 376.741ms、305,728,155 bytes
- legacy JSON migration 100: 45.643ms、26,086,504 bytes、1000: 261.232ms、244,749,580 bytes
- search index build1446:24.371ms、17,510,446 bytes。reused1446:1.523ms、462,464 bytes。reused14460:16.095ms、4,593,176 bytes。
GC.GetTotalAllocatedBytesのプロセス累積差分であり、ピークheap/RAMではない。まずハーネスが計測対象以外の合成データ作成・fixture配信/準備・assertion等を含んでいないか確認し、元と同条件でbaselineを取得。SDK、CPU、GC、入力データ、準備/測定境界を一致させる。処理ステージ別の時間・割当・ファイル読込回数/bytes・HTTP要求/bytes・JSON解析回数を適切に計測し、必要時dotnet-trace等の利用可能な公式ツールでallocation hotspotを調査。測定可能なpeak managed heap/working set等は意味と制約を区別し記録。推測だけで修正しない。

## B. v2配信のメモリ/IO効率と安全性
GitHubで確認したPlayerCatalogDistributionService.csの現行経路:
- LoadOrFetchShardAsyncが新規shardごとに_shardCacheGateを取りEnforceShardCacheBudgetAsyncを実行。
- EnforceShardCacheBudgetAsyncはcurrent/previous envelopeを毎回ReadAllTextAsync→Deserialize<CacheEnvelope>→ParseManifestし、巨大なCatalogJsonを繰返し読み込む。全27更新時の主要候補。更新単位で検証済みmanifest/保護hash集合/容量情報を再利用する等の設計を、競合とキャッシュ整合性を考慮して検討。
- ReadEnvelopePathAsync/LoadEnvelopeAsync、生成catalogのSerialize→TryParse、ActivateEnvelopeAsync、CleanupShardCacheAsyncで重複読込/再解析がないか計測する。旧形式復旧、hash検証、全件構造検証を省略して高速化しない。変更なしの場合も同一revision異内容拒否・キャッシュ破損検知を維持し、安全な同一世代再利用を検討。
- budget処理でtotalをfile.Delete成功前に減算する現行コードを確認。削除失敗時に実容量を過小評価しないよう再現と修正を検討。置換時の既存ファイルサイズ、並行保存、進行中世代の保護、active/previous保護、異常/破損/過大shardの回復、キャンセル後・再起動後のcleanupを検証。上限超過を許容しない。不要な多重JSON読込を削減しても、トランザクション相当の原子的な世代切替、失敗時旧データ保持、revision rollback禁止、UTF8/byte/hash/サイズ/ID/カテゴリ/出典/manifest契約、4並列制御、45秒deadline、no downgradeを維持。
- 1shard変更で全世代の正当性検証が必要なことと、何度も同じデータを解析することを区別。必要な検証を共通化する場合はPython validatorとC#契約一致、旧データ互換・安全を再現テスト。
優先参考目標（保証値ではない）：all27変更の累積割当を50%以上減らし、one-shard/no-changeも有意に改善する。上限・安全性を緩めず同条件前後比較。目標未達なら主要残存hotspotと測定値を報告。時間/割当両方を比較し劣化を明記。実Android性能とは区別。

## C. SQLite移行・検索の割当量
1000件移行の約245MB割当をステージ分解。ScheduleSqliteRepositoryのJSON要素処理/各行INSERT、ScheduleCacheStore/legacy importerの変換、重複シリアライズ、SQL command/parameter生成等を実測して原因を特定。必要ならstatement/parameter再利用、不要なDOM/文字列/コレクション生成削減等の最小修正。season/category・試合ID、スコアペア、部分取得、保存時刻、旧ファイル保持、idempotent migration、rollback、観戦予定メモ/座席保持を回帰テスト。100/1000件同条件前後を比較。検索は現状の1.5msが良好なので再利用時の割当や大規模入力に明確な改善がある場合のみ対応。検索結果・順序・別名・学校・カテゴリ・履歴・キャンセル維持。

## D. Infrastructureの重点異常系テスト
Batch11 Core行93.2%/分岐78.2%、Infrastructure78.2%/60.9%、合算84.3%/69.4%。前回の改善はPlayerPositionMatcherに集中してInfrastructure未改善。今回、低カバーと報告されたLeagueOneDatabase18.8%、ScheduleCacheStore47.1%、TeamCatalogParser47.0%、ScheduleFetcher59.0%、PlayerCatalogDistributionService57.1%の重要な分岐に集中。B/Cの修正の回帰と併せ、broken cache/旧世代復旧、サイズ境界、不正redirect/HTML/manifest、途中失敗・タイムアウト・キャンセル、DB初期化/競合/失敗/rollback、未来季の正常空・部分・完全、更新時の既存ユーザー情報保持を検証。数値だけのテストは禁止。既存coverage-maui11.shの修正済みmodule集計で候補ありの同条件比較。参考目標Infra分岐70%、合計75%。達成できない場合、未網羅の重要分岐、追加可能なテスト、実機固有で測れない理由を分離。低リスクの網羅を延々と追わない。MAUI UI/Pythonは対象外。

## E. APK artifact SBOM・ライセンス通知の残作業
Batch11の123 package metadata照合は再利用。現行Release APKの実ファイル一覧/ABI/native .so、DEX/JAR/AAR、managed assembly store/trimmed assembly、runtime packs、フォント等を、obj/project.assets.json、publish/packaging intermediates、解決済みNuGet assets、MSBuild出力（必要時binlog・対象項目、秘密情報を保存/コミットしない）と結びつける。利用可能な公式SBOMツールやAPK analyzer/assembly store toolingを必要に応じ確認し、Cloudで実施可能な対応関係をartifact-levelに記録。厳密同定できないbundleは出自候補/確認根拠/限界を明示。ファイル名一致のみで確定しない。ビルド専用/test専用と配布対象を分離。
実際に必要なLICENSE/NOTICE/著作権表示をupstream原文・パッケージ資産・APK収録と照合して不足を追加。99件のMIT AND Apache-2.0等を単一ライセンスと誤認しない。OpenSans、Glide、SQLite、MAUI/.NET runtime、AndroidX等。全123がAPK収録とは扱わない。SPDX/CycloneDX等の機械可読形式が既存ツールで安全に生成可能なら採用、そうでなければ追跡可能なCSV/JSON。技術的照合と法的許諾は別。画像・ロゴの公開規約/出典整理はできる範囲で行い、許諾が不明なものを明記、無断公開・削除・置換しない。

## F. Cloud最終判定と検証
変更箇所は再現テスト→最小修正→対象テスト→最終C#全件/coverage候補あり、Python全件、revision11のPython/C#配信検証（配信経路変更時必須）、同一条件Release benchmark、Debug/Release、NuGet脆弱性監査、APK manifest/ABI/署名/サイズ/hash/通知資産、diff check。既往の結果を活用し、coverage実行と全件テストの重複を避ける。基準404 C#/26 Python、APK32,584,106 bytes、警告エラー0、min24/target37、arm64-v8a/x86_64、Debug証明書。生体認証権限除去・backup除外を維持。旧v1出典不足2、製品v2 revision1旧A競合3/出典不足2は選手事実担当の残件。候補データを製品にコピーしない。
docs/phase0/batch-12.md、performance-batch-12.md/json/csv、coverage-batch-12.md、artifact SBOM/NOTICE照合記録、現行仕様、レビュー台帳を必要範囲で更新。計測生ログ・秘密・APK・鍵・個人データはGitへ追加しない。新規変更はレビューし、既往全文確認記録を再利用。
ユーザーがこの指示を渡した場合、開始SHAを祖先とするcodex-work/batch-12への通常commit/pushのみ許可。既存同名branchは履歴保護。main、過去ブランチ、codex-instructions、player-data-review、正式player-dataの変更、force push、merge、PR、release、GitHub Actions起動、APK外部送信禁止。workflow存在時push保留。差分、git diff --cached --check、push後remote SHA、main/データbranch不変を確認。
報告: 原因と証拠、修正、全測定前後（時間/割当/通信/反復/条件）、カバレッジ、テスト・ビルド、SBOM同定数/未同定範囲と理由、残課題、SHA、モデル確認可否。残件をCloudで対応可能/Cloud環境制約/実機ローカル必須/ユーザー法務データ担当に分類。Cloudで解消可能な重要課題は連続して実施し、実機未確認や事実/権利の制約をCloudコード不具合と混同しない。ローカルへの引継ぎ判定はChatGPTが行う。

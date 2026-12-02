# 統合バッチ10 実施記録

実施日: 2026-12-02。作業ブランチ: `codex-work/batch-10`。開始SHA: `ebad0e6b65274896a19e497ef55e45277974e2a4`。Batch指示書: `c0d94f41c68e9402eab1c957c0c3832444c13482`。mainは変更していない。

## 全体レビューと母数

Batch 09は残り89件と記録していたが、これは製品コード/テスト/設定/スクリプト154件に今回追加の9件を加えた163件(74全体確認、30部分確認、59未確認)の差である。別表に「その他設定」4件(.gitignore、LICENSES.txt、launchSettings.json、global.json)があり、全体では未完了93件だった。

- 製品コード24件: 全文確認。詳細パスと開始blob IDは`file-inventory.md`/レビュー指摘参照。
- テスト35件: 全文確認（既存C# testとPython testの未確認分）。ツール16件: 全文確認。Platform設定14件: 全文確認。別枠設定4件: 全文確認。
- 開始時blob IDと個別確認行は[`batch-10-review-ledger.md`](batch-10-review-ledger.md)。残存93件の全レビューを完了。仕様書42ファイルは逐条全件レビューしていない。

## 確定した修正

1. `ScheduleSqliteRepository`は成功した部分取得行で`$partial=1`を計算するが、UPSERT更新式で`is_partial=0`固定だった。既存完全データのあとに部分取得を保存する再現テストが修正前に失敗し、`excluded.is_partial`を使う修正後に通過。部分データを完全データと誤表示する問題を修正。
2. legacy選手キャッシュ読込時は32MiB制限があったが更新比較の`ReadAllTextAsync`では制限がなかった。32MiB+1 byteの既存cacheで新しい正常データを更新するテストを追加し、同じ上限を比較にも適用。
3. v2 shard cacheは512KiB超過で`InvalidDataException`を投げるが、無効cacheとして扱わず再取得しなかった。oversized cacheからの再取得テストは修正前に失敗し、無効ローカルcacheを再取得可能にする修正後に成功。
4. AndroidX.Biometric AARが宣言し、アプリが使用しない`USE_BIOMETRIC`/`USE_FINGERPRINT`をmanifest mergeで除去。Release merged manifestに権限がないことを確認。

3不具合テストはTDDでRED→GREENを確認。修正は分散SQLite、キャッシュサイズ安全性、Android宣言権限に限定。

## コードレビュー結果とR22/R10/R14

- 上記以外に、今回の残存ファイルから発生条件・影響を特定できるP1以上の追加不具合は確定しなかった。これは記録した全文ファイルのレビュー結果で、仕様書逐条監査や端末実測を意味しない。
- Ranking retryは既にWebView失敗後にボタンを表示し、再読込を実装。URL許可はHTTPS/default port/no-userinfo/公式host境界で、関連テストあり。実機挙動は未確認。
- DIは主要DB/network/data servicesをSingleton登録し、更新共有/SQLite整合と合う。StylesはXAML基礎styleとC# theme/component helperで役割分担。ページ固有局所指定は残るが視覚回帰なしに一括変更しない。
- 詳細はreview ledger。個別の根拠がない箇所に指摘を捏造しない。

## カバレッジ・テスト・データ

- C#全件、revision 11候補あり: 391成功、0失敗、0スキップ。候補なしは390成功、0失敗、1スキップ。スキップはrevision11 candidate manifest依存test。
- Python全件: 26成功、0失敗。
- Coverage: Core+Infrastructure総合84.1%行/68.5%分岐。Batch09から実質同値。Infrastructure分岐70%、総合75%目安は未達。詳細: [`coverage-batch-10.md`](coverage-batch-10.md)。
- revision 11 Python validator: 有効、2026-27、revision 11、1451 players、27 shards、representative source gap 0、legacy conflict 0。C#候補統合テスト成功。候補player dataは製品branchへコピーせず、個別事実確認は別担当。
- Android Debug build: 成功、0 warning/0 error。Release build: 成功。APK package `com.tksapec.onerugbynavi2`, minSdk24,targetSdk37, debug署名。merged permissionはINTERNET/ACCESS_NETWORK_STATEとAndroidX generated dynamic receiver permissionのみ。APK署名確認済み。debug証明書で配布不可。
- Vulnerability audit: `dotnet list package --vulnerable --include-transitive`で脆弱パッケージなし。
- `git diff --check`成功。

## 性能

既存検索性能テスト（fixture/10倍合成catalog、index構築と5回検索比較）を実行。テスト全体約5.9秒の成功を確認したが、loggerは個別計測値を出さずp50/ばらつき/alloc値が取得できなかった。revision11 shard C#検証とSQLite migration testsは機能経路を実行するが、同期/migration/bytes/memoryを実測していない。条件と不足点を[`performance-batch-10.md`](performance-batch-10.md)に記録。性能改善を未計測値で断定しない。

## セキュリティ・ライセンス

- AndroidX Biometric AARのmanifestから不要権限の発生元を特定。source manifestにはネットワーク権限だけを保持し、merge resultで生体認証permissionを除去。
- 依存パッケージ脆弱性0件。
- Release APKに`assets/LICENSES.txt`とAndroidX由来LICENSE.txt 9件を確認。通知ファイルにBiometric/Credentials情報とAPK内assetsを追記。ただし123 NuGet推移依存/native asset全ての個別attributionと第三者NOTICE完全対応は未完。公開配布前の監査事項。画像の権利も法的確定はしていない。

## 仕様書

`OneRugbyNavi2_SPECIFICATION_UPDATED.md`に現行仕様とpending acceptanceを追記し、旧仕様履歴は残した。42文書の逐条一致は未完。現行snapshotはAndroid API、offline SQLite、部分取得状態、独立選手配信、revision11検証、通知未対応、Cloud署名制約を明記。

## 残存課題分類

### Cloudで対応可能

- 仕様42文書の逐条レビュー、旧章の現行/廃止/未実装分類。
- 本番相当条件のp50/variance/alloc/network bytes/SQLite I/O性能計測、分岐カバレッジ拡大。
- 123 transitive dependency/nativeの完全license/notice SBOM比較、画像出典/権利一次資料整理。
- 旧カタログの既知source gap/category conflictはデータ担当確認が必要。製品データは今回変更しない。

### Cloud環境の制約

- Emulator、Appium、KVM、接続deviceなし。APK install、画面撮影、UI計測は未実施。
- APKはCloud debug証明書。配布署名済みではない。

### 実機必須

- TalkBack、文字倍率、コントラスト、端末幅/回転、backup/restore、画面遷移実操作、起動/描画時間。

### ユーザー承認・外部手続き

- 正式署名、ストア公開、外部一般配布。
- 画像の配布権利について必要な権利者/法務判断。

## 変更ファイル

Product: `Core/OneRugbyNavi2.Core/PlayerCatalogCache.cs`, `Infrastructure/OneRugbyNavi2.Infrastructure/PlayerCatalogDistributionService.cs`, `PlayerCatalogUpdateService.cs`, `ScheduleSqliteRepository.cs`, `Platforms/Android/AndroidManifest.xml`.

Tests: `tests/OneRugbyNavi2.Core.Tests/PlayerCatalogDistributionTests.cs`, `PlayerCatalogUpdateTests.cs`, `ScheduleSqliteRepositoryTests.cs`.

Docs: `LICENSES.txt`, `OneRugbyNavi2_SPECIFICATION_UPDATED.md`, `docs/phase0/batch-07-dependencies.md`, `file-inventory.md`, `batch-10-review-ledger.md`, `coverage-batch-10.md`, `performance-batch-10.md`, this file.

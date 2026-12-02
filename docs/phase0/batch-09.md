# 統合バッチ09 実施記録

実施日: 2026-12-02
作業ブランチ: `codex-work/batch-09`（mainは変更しない）
開始SHA: `a95fbbc8615af044f74cf469b8f404498efd02cf`。指示書: `7edc54b4508fc296f364c38c0560275c3e432cc5`。

## 実施内容

- Android Auto BackupとDevice Transferから、観戦計画SQLite本体および`-wal`/`-shm`/`-journal`を除外した。MAUI Androidの`AppDataDirectory`がFilesDirに対応するため、既存のdatabase-domain除外だけでは対象外だったfile-domainを明示した。端末での復元確認は未実施。
- ブラウザーへ渡す外部URLからuserinfo付きURLを拒否し、`https://trusted.example@attacker.example`型の表示偽装を抑止。公式クラブページリンクにも同じ検査を適用。
- 日程/チームカタログHTTP応答に4MiB上限を設け、公式HTTPクライアントの自動redirectを無効化。手動リダイレクト後のorigin変更を拒否し、stream取得・読込にキャンセルを伝搬。
- チーム画像取得をLeague Oneの既知S3ホスト・HTTPS・既定ポートに限定し、自動redirectを無効化。
- 旧選手カタログキャッシュ32MiB、チームindexキャッシュ4MiBのサイズ上限を追加。
- Python v2 validatorは従来、manifestのshard pathを検証する前に`root / path`を読み込んでいた。`../`でrelease外ファイルに触れる合成再現テストをREDで確認後、許可パス、root内realpath、manifest/shard/合計サイズを読込前に検査し、manifest JSONのroot型も検証するよう修正。
- 2027-28の26/28チーム構成を使うチームカタログ合成テストを追加し、翌シーズンのチーム数固定化を防ぐ。
- MAUI 11環境用のカバレッジスクリプトと記録を追加。

セキュリティ変更は新設した回帰テストを含めて検証した。上限値は現行の公開データ規模を踏まえた防御値であり、将来の公式ソース肥大化時には観測後に見直す。

## 全コードレビュー状況

基準ツリー304 tracked pathsの台帳を[`file-inventory.md`](file-inventory.md)に保持。製品C#/XAMLは75ファイル中51全体確認、24部分確認、未確認0。Android/他platform設定20件は6全体確認・14未確認。project/solution設定4件は全体確認。既存テスト37件は2全体確認・5部分確認・30未確認。Python/shellツール18件は2全体確認・1部分確認・15未確認。従ってtracked code/config/script/test 154件は65全体確認・30部分確認・59未確認。今回追加した製品コード3件、テスト5件、カバレッジscript1件は全体確認。仕様文書41件とデータ・画像105件はコード本文レビューの対象と区別して未確認扱い。

従って、全ソースと全設定の読み切りは未完了であり、「全コードレビュー完遂」とは判定しない。Cloudで継続可能な優先対象は部分確認の24製品ファイル（特に`PlayerCatalogDistributionService.cs`、`ScheduleSqliteRepository.cs`、`ScheduleViewModel.cs`、`PlayerSearch.cs`）、未確認Android/iOS/Windows/MacCatalyst/Tizen設定14件、テスト30件、保守スクリプト15件。未確認一覧は台帳の各カテゴリ行を参照。レビューを確認した範囲で、上記以外に再現条件と根拠を伴う新たな重大不具合は確定できなかった。未確認ファイルの不在を意味しない。

## 検証結果

- C#テスト: 388成功 / 0失敗 / 0スキップ（revision 11候補manifest設定）。
- Python unittest: 26成功 / 0失敗。
- revision 11 Python validator: 有効、2026-27、1,451選手、27 team shards。representative-history source gap 0、legacy conflict 0。個別選手の一次資料内容の真偽はこの構造検証では保証しない。候補データは本ブランチに含めない。
- 現行製品v2データrevision 1: 1,446選手、27 team shardsで構造上有効。ただし既知legacy category conflict 3、representative-history source gap 2を出力。
- カバレッジ: [`coverage-batch-09.md`](coverage-batch-09.md)。Core 92.6%/76.4%、Infrastructure 78.2%/60.9%、総合84.1%/68.5%（行/分岐）。
- NuGet脆弱性検査（transitiveを含む）: 3プロジェクトで脆弱パッケージなし。
- Debug Android build: 成功、警告0、エラー0。
- Release Android publish: APK生成。`aapt`でpackage/version、minSdk24、targetSdk37を確認。`apksigner verify`成功。APK SHA-256: `932c4d4526c1b25aaeb967a3c7c49240cdd96ce38ddbfad5fe9c369fe876c0e8`。Cloud debug証明書であり公開署名用ではない。
- APK merged manifestにはINTERNET/ACCESS_NETWORK_STATEに加え、MAUI→Essentials→AndroidX Credentials依存由来の`USE_BIOMETRIC`/`USE_FINGERPRINT`が含まれる。アプリソースに生体認証API利用は見つからなかったが、MAUI共通依存のmanifest mergeなので無条件には取り除いていない。MAUI配布ビルドの最小権限差分確認を残す。
- 静的なAndroid backup XMLテスト成功。エミュレータ、ADB端末、/dev/kvm、Appiumが利用できず、インストール・画面・backup/restore・アクセシビリティ実測は未実施。

## 残課題の分類

### Cloudで対応可能（未完了）

- 既存テスト31件、Python/shellツール17件、Android/他platform設定14件、仕様資料の全体レビュー。未確認箇所を残したため、全コードレビューは未完了。
- SQLite移行/日程取得と選手v2差分同期の要求数・転送量・処理時間・メモリ計測。対象処理を含めこのバッチでは性能測定を実施していない。
- Infrastructureの分岐カバレッジ拡大、UIレベルの自動化（CloudにAndroid runtimeが整備できる場合）。
- 静的な依存ライセンス一覧の全推移依存再照合と、ファイル単位のlicense/notice整合確認。
- MAUI/AndroidX依存がmerged manifestへ加える生体認証permissionの必要性確認（`dotnet nuget why`でMAUI Controls→Essentials→AndroidX Credentials→Biometricを確認）。

### Cloud環境の制約

- 現環境にAndroid Emulator/Appiumがなく、KVMも公開されていない。ADB devicesは空。Android SDKでビルドはできるが仮想実機起動不可。
- Release APKはdebug証明書で生成されるため、実署名・配布準備はできない。

### 実機・ローカル環境が必須

- Android端末での画面サイズ/文字倍率/ TalkBack/アクセシビリティ確認、起動/描画性能、端末 lifecycle、実バックアップと復元、APKインストール。

### ユーザー承認・外部手続きが必要

- リリース用署名鍵の供給と正式署名、ストア公開、外部公開操作。今回実施していない。
- revision 11の選手データは構造検証済みだが、個別事実の一次資料確認と正式採用はデータ担当のレビューが必要。

## 使用資料

- Android Auto Backup: https://developer.android.com/identity/data/autobackup
- MAUI file system helper: https://learn.microsoft.com/dotnet/maui/platform-integration/storage/file-system-helpers
- dotnet-coverage: https://learn.microsoft.com/dotnet/core/additional-tools/dotnet-coverage


## R01〜R26 継続判定

前回の根拠は[`batch-08.md`](batch-08.md)に保持し、今回確認できた差分を反映する。未確認を解消済みに読み替えない。

| ID | Batch 09判定 | 根拠/残件 |
|---|---|---|
| R01 | 対応済み（既往維持） | MAUI/.NET 11、Android API 24。Debug/Release再検証成功。 |
| R02 | 部分対応 | season世代ガード。端末でシーズン変更競合再現なし。 |
| R03 | 対応済み（既往維持） | 更新失敗時の表示キャッシュ保持。今回変更なし。 |
| R04 | 対応済み（既往維持） | JST既往。実端末カレンダー動作は未確認。 |
| R05 | 部分対応 | カテゴリ別部分データ保持。更新日時の端末表示は未確認。 |
| R06 | 改善済み（既往維持） | 原因区分を維持。ストレージ故障実機試験なし。 |
| R07 | 対応済み（既往維持） | season internal key。 |
| R08 | 部分確認 | 検索機構は維持。検索性能の新規測定なし。 |
| R09 | 対応済み（既往維持） | Shell route。端末戻り履歴は未確認。 |
| R10 | 部分改善 | 既往のDI登録を維持。全画面service寿命の棚卸し未完。 |
| R11 | 技術検証合格 | revision 11候補Python/C#検証。個別事実確認・採用は未完。 |
| R12 | 部分改善 | ロゴ取得元制限とHTTP応答上限。実メモリ使用量は未測定。 |
| R13 | 対応済み（既往維持） | 同日試合順。今回変更なし。 |
| R14 | 部分改善 | 共通styleとタップ領域を維持。全画面重複棚卸し未完。 |
| R15 | 未確認 | Androidのswipe/touchは実機未確認。 |
| R16 | 対応済み（既往維持） | 観戦予定matcherは曖昧一致を拒否。 |
| R17 | 部分対応 | カテゴリ単位保持。公式データ時点の結合検証なし。 |
| R18 | 対応済み（既往維持） | 得点と終了判定の既往テスト。今回変更なし。 |
| R19 | 部分確認 | 詳細取得失敗状態。全異常形状の検証は未完。 |
| R20 | 部分改善 | 2027-28で26/28チームを受け入れる合成テスト追加。実公式編成データなし。 |
| R21 | 対応済み（既往維持） | DB初期化single-flight。繰返し実機起動なし。 |
| R22 | 未確認 | Rankingの失敗後再試行・離脱中応答を今回レビュー完了できず。 |
| R23 | 部分改善 | 現行仕様スナップショット追記。旧章の逐条突合せは未完。 |
| R24 | 改善済み（既往維持） | project reference構成。今回変更なし。 |
| R25 | 対応済み（既往維持） | deadline/timeout/cancellation。通信response読込にもcancel適用。 |
| R26 | 部分改善 | APK内`assets/LICENSES.txt`とAndroidXのLICENSE.txt 9件を確認。全推移依存との1対1照合と画像権利の法的確認は未完。 |

## APK/ライセンスの範囲

最新APK内に`assets/LICENSES.txt`、AndroidXの`META-INF`配下にLICENSE.txt 9件が収録され、APK署名検証も通過した。Nuspec依存一覧は[`batch-07-dependencies.md`](batch-07-dependencies.md)を参照。全ての展開native/managed componentをライセンス一覧と1対1で照合したとは扱わない。ロゴ画像の由来・規約・配布許諾もCloudの静的調査だけでは確定できず、配布前の法務/権利確認対象。

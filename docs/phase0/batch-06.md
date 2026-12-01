# 統合バッチ06 実施結果

実施日: 2026-12-01 (UTC環境)
対象開始: `codex-work/batch-05` / `d5ce9175fc7703bf44b9cc24002a82ebdf677b8e`
作業先: `codex-work/batch-06`。mainへの変更なし。

## A. MAUI 11 / Android移行

- .NET SDK `11.0.100`、MAUI Android workload `11.0.0`、stable workload set `11.0.100.1`、JDK `17.0.20.1` を使用。プレビューworkloadは採用していない。
- アプリTFM `net11.0-android`、Core/Infrastructure/テスト `net11.0`。Android最低OSは `SupportedOSPlatformVersion=24.0` (Android 7.0)。生成APKで `minSdkVersion=24`、`targetSdkVersion=37` を確認。
- ビルド環境に Android SDK API 37.0、Build Tools 37.0.0、platform-toolsを導入。セットアップ/doctor/envスクリプトを追加し、旧.NET 9環境は副次配置のまま保持。初期化済み/完全な空環境への再実行までは検証していない。
- `Microsoft.Data.Sqlite.Core` を11.0.0へ合わせた。native SQLite providerは3.0.5を維持。MAUI 11のAndroid x86はサポート対象外とし、APK内のABIを別途記録する。NativeAOTは使用しない。
- MAUI 11で非推奨となったAlert/ActionSheet APIをasync版へ移行。API 35以降で無視されるstatus bar色設定を旧APIレベルだけに制限し、XAMLのobsolete style/expand指定とイベントnullable警告を除去。
- アプリID/データ保存場所/選手データ/配信URL/署名設定は変更していない。既存APKからの上書き更新、同一署名、実機DB移行は未確認。公式署名鍵の生成・変更はしていない。

公式資料: [MAUI support policy](https://dotnet.microsoft.com/en-us/platform/support/policy)、[Android minimum API level](https://learn.microsoft.com/en-us/dotnet/core/compatibility/maui/11/android-minimum-api-level)、[What's new in .NET MAUI 11](https://learn.microsoft.com/en-us/dotnet/maui/whats-new/dotnet-11?view=net-maui-11.0)。MAUI 11は2026-11-10リリース、サポート期限2028-05-09。最低Android API 24はMAUI 11のプラットフォーム要件と一致する。

## B. 観戦予定

- 観戦予定キーへ季節/カテゴリを含め、異なる試合の誤統合を防止。SQLite schema v3→v4移行はトランザクション化し、座席・メモ・チケット・履歴を維持する実データ形状のテストを追加。
- 日程同期を既存行の更新専用にし、削除済み予定の再作成やユーザー入力の上書きを防止。座席/メモ/観戦済み/チケットを個別列更新し、更新競合を減らす。カード操作の連続実行をbusy制御。
- 保存済み予定の詳細表示は同季・同カテゴリのSQLite日程から照合し、一致時に既存の詳細情報を再利用。オフライン/不一致は保存情報へフォールバックし、その旨を表示する。
- Android cloud backup / device transferからSQLite database domain全体を除外。観戦メモ/座席は端末内のみで、機種移行対象外となる旨を画面に記載。復元動作は実機未確認。
- 過去の未観戦予定を区別する表示を追加。削除・同期競合・schema migration等はC#テストで確認したが、プロセス強制終了時の実DB中断復旧、連打/ライフサイクル、読み上げや戻る挙動は実機未確認。

## C. 翌シーズン・同期

- チーム一覧取得を年指定URLへ一般化し、2026以外へ2026年の27チームやdivision別12/8/7件を強制しない。2026固有の名称/ロゴ別名を2027以降へ適用しない。2027 URLと再編カタログの合成テストを追加。
- 実際の次季チーム構成、公式ID、チーム名称/改名は未確認。日程サイトにその季の一覧が未公開なら既存の明示的fallback/未公開状態を使い、チーム構成を推測・捏造しない。
- player-dataの事実ファイル/manifest/shardsは変更・公開していない。v2検証は1,446選手/27チーム/27 shardの構造検証を通過。未解決事項は代表歴出典不足: ハンター・パイサミ、グラント・ウィリアムズ。legacy A区分競合: `leagueone-138-484490` 落 和史、`leagueone-138-483498` 繁松 哲大、`leagueone-138-山崎昇悟` 山崎 昇悟 (全て豊田自動織機シャトルズ愛知、カテゴリA、season 2026-27、既存根拠 League One news 6091)。内容はChatGPTの事実調査へ引き継ぎ。
- 旧カタログvalidatorは上記代表歴出典不足2件によりexit 1。ここでは選手データを変更していない。
- 30秒HTTP timeoutと季節世代キャンセルの全体経過時間保証、SQLite/旧JSONの全エラー原因をUIで区別する機能、画像キャッシュ総量制限は未対応。

## D. レビューとリリース準備

| 項目 | 結果 |
|---|---|
| R01 | 対応: MAUI 11、min API24へ移行 |
| R02-R05, R07-R09, R11-R13, R16-R18, R25 | 前フェーズの検証結果を維持。今回の差分に関連した範囲を再確認。端末挙動は未確認 |
| R06/R19 | 部分対応: 予定詳細/SQLiteの失敗時保持を確認。旧JSONキャッシュの詳細なエラー分類と全取得経路の画面表示は残る |
| R10 | 部分対応: 既存DI登録を維持。全画面/サービスのDI統一は対象外 |
| R14 | 部分対応: obsoleteなListView global styleを除去、XAML/C#全体のスタイル棚卸しは未完 |
| R15 | 端末タッチ/ライフサイクル確認なし |
| R20 | 部分対応: 次季で2026固定件数・表示名/ロゴを流用しない。季節カタログの版管理・実チーム情報は未完 |
| R21 | 既存DB初期化の改善と前フェーズのテストを維持。実機反復起動は未確認 |
| R22 | 明示的な再読込を維持。UI再試行の端末確認なし |
| R23 | 既存仕様書の旧記述整理が残る |
| R24 | テストプロジェクトが製品ソースを直接リンクする構造が残る |
| R26 | SQLite関連のライセンス告知で `Microsoft.Data.Sqlite.Core` の表示バージョンを11.0.0へ更新。全間接依存の網羅的ライセンス棚卸し/法務確認は未実施 |

Releaseビルドで最初に `NETSDK1094` (ReadyToRun runtime packageがない) を確認した。Android用ReleaseでReadyToRunは利用しないため、`.csproj` に `PublishReadyToRun=false` を明示し、標準ビルドを再実行した。AndroidはCoreCLRで実行する。APKはdebug証明書で署名され、正式配布署名ではない。

静的UIレビューでは、実機なしのため48dp、文字拡大、横画面、ダークモード、スクリーンリーダー、ネタバレ防止、戻る/タブ履歴は受入確認できない。実機受入試験項目: Android 7/API24と現行Androidで新規導入/同署名旧版上書き、SQLite native load・schema移行、offline/season switch、日程/選手更新、試合詳細、観戦予定/座席/メモ保持、各画面・設定、画面拡大/回転/読み上げ、backup除外を確認する。配布署名鍵と正式配信先アクセスは今回使っていない。

## E. 検証記録

| 検証 | 結果 |
|---|---|
| C# Core tests (.NET 11) | 349 passed / 0 failed / 0 skipped |
| Python tests | 21 passed / 0 failed / 0 skipped |
| player-data v2 | 構造検証成功: season 2026-27, revision 1, 1,446 players, 27 teams, 27 shards。未解決review: 代表歴出典2、legacy A競合3 |
| player catalog legacy validator | 失敗: 上記代表歴出典不足2件。既知データ品質問題であり今回未変更 |
| Android Debug | .NET 11 / API37 SDK、0 warnings / 0 errors |
| Android Release | 成功: 0 warnings / 0 errors。Release APK 31,850,788 bytes。manifest package `com.tksapec.onerugbynavi2`, versionCode 10000/versionName 1.0.0, min 24/target 37。native ABI `arm64-v8a`, `x86_64`。APK署名検証は成功したが、証明書はAndroid Debug default (SHA-256 `9d840b5d4d2bac5e53a315284aef5200187a46711ff7dcd80f432ffbe0e0cb51`)、配布署名ではない |
| 脆弱性監査 | `dotnet list ... --vulnerable --include-transitive`: 検出なし |
| Emulator / UI / install | 未実施。CloudにAndroid端末とKVMなし。画面/署名/runtime受入済みとは扱わない |

`git diff --check` と C# analyzer format verify は成功。Release最適化警告として linker trimming の注意文が出力されるが、ビルド警告数は0。Android runtime/署名アップグレード/実機の画面・アクセシビリティ・性能は未検証。

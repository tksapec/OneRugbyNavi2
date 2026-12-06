# 統合バッチ03 実施記録

2026-12-01。作業ブランチ `codex-work/batch-03`。基点は `codex-work/batch-02` の `bc44d763e278a648152913a8b5bd2aeaf63d7816`。アプリ機能、選手カタログ配信、登録カテゴリ、試合データ整合性の変更を実装した。詳細仕様は `docs/codex/batch-03-combined.md` と参照追加仕様を参照。

## 実施内容

- SQLite provider を `Microsoft.Data.Sqlite.Core 9.0.5` と `SQLitePCLRaw.bundle_e_sqlite3 3.0.5` に移行。Android APKにはSQLite 3.53.4のarm64-v8a/x86_64ライブラリが含まれ、LinuxテストでSQLite実バージョン・DB seed・トランザクションを検証した。端末上のAndroid実行は未確認。
- 既存の画面機能を保ちつつShellに「ホーム・日程・チーム・選手・その他」の5タブを構成。ホームはローカルキャッシュからお気に入りの試合を表示し、その他から順位・更新・アプリ情報へ移動する。
- `Core/OneRugbyNavi2.Core` を作成し、UI非依存の試合並び替え・スワイプ・画像シグネチャ検証を分離。
- 選手配信v2のmanifest、シーズン/チーム単位のSHA-256不変shard、archive shard、サイズ/世代/重複/カテゴリ検証、オフラインキャッシュ、v1互換経路を追加。新カテゴリはシーズン定義を通じて追加できる。
- 初期v2データは現行1,446件をチーム単位に機械変換した候補で、氏名・所属・経歴等の事実は調査・更新していない。旧2026-27 Aカテゴリは競合状態、根拠が不十分なカテゴリは未確認として保持。既知の出典不足も未解決のまま記録した。正式な `player-data` ブランチへの公開は行っていない。
- カテゴリのシーズン/根拠/有効日/競合を表現し、カテゴリフィルターとチーム別件数を追加。試合データは重複IDの曖昧な統合を抑制し、進行中へ遷移した古い得点の残留を防ぐ。
- `docs/player-data-maintenance.md` にChatGPT担当の調査・更新・検証・安全な公開手順を記録。

## 検証結果

| 検証 | 結果 |
|---|---|
| Python unittest | 16件成功、0失敗 |
| C# unit tests | 296件成功、0失敗、0 skip |
| Android Debug | 成功、警告2、エラー0 |
| Android Release | 成功、警告2、エラー0 |
| NuGet脆弱性監査 | アプリ/テストとも該当なし（NuGet.org照会時点） |
| v2データ検証 | 1,446件、27チーム/27 shard、manifest・各shardの整合性成功 |
| JSON schema構文 | manifest/shardとも有効JSON |
| APK内SQLite | Debug/Release双方にarm64-v8aとx86_64。SQLite 3.53.4パッケージのハッシュと一致 |
| `git diff --check` | 成功 |

既知のビルド警告は `MainActivity.cs` のAndroid 35以降で非推奨のStatusBar API（CA1422）と、`MainPage.xaml` の未コンパイルBinding（XC0022）。Android Emulator/ADBデバイスはなく、インストール、画面キャプチャ、UI自動/アクセシビリティ/性能検証は未実施。

## OSS/設計判断

- SQLitePCLRaw bundle/provider と SQLite native package のライセンス表示を `LICENSES.txt` に追加。既存のMicrosoft.Data.Sqlite/EFライセンスを参照し、Apache-2.0とSQLiteのPublic Domain表記を収録。
- eShop MAUI、CommunityToolkit.Mvvm/Maui、Android Offline-first資料を比較候補とした。今回の小規模画面/キャッシュ導線では新規Toolkit導入を避け、既存コードへの最小統合とSQLite provider交換を優先。配信データのrevision・ハッシュ・不変shard、キャッシュ優先表示はoffline-firstの候補パターンに沿う。
- 参照: https://github.com/dotnet/eShop (MIT); https://github.com/CommunityToolkit/MVVM (MIT); https://github.com/CommunityToolkit/Maui (MIT); https://developer.android.com/topic/architecture/data-layer/offline-first; https://learn.microsoft.com/dotnet/maui/data-cloud/database-sqlite

## 残課題

- 旧カタログで既知の出典不足2件と2026-27 A区分の競合は、選手事実をChatGPT担当とする指示に従い解決していない。検証レポートは他にも旧Aの競合3名を検出。
- クラウド端末上でAndroid emulator/deviceが確認できず、画面を操作した実地確認なし。SQLite Android runtimeを実端末で検証する必要がある。
- `player-data` 移行候補の公開・API上の正式配信確認は未実施。raw URLは既存mainに存在しないため、初回はv1フォールバックになる。
- Release linker warningのある実APKの起動、実画面での5タブ/テーマ/文字拡大/アクセシビリティをPhase後続の端末受入項目とする。

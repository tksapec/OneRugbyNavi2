# Phase 0 調査記録 (未完了)

対象: main / ef71554180084bbbecc5575c14581e7a434b8f1c。2026-12-01確認。開始時は work / 421e5a53331ca443030e1ee5e5efcd88051f0b26、クリーン。origin/mainは指定SHAと一致。mainを取得して切り替えた。workとmainの間には48ファイルの差分があり、workを調査対象にはしていない。リポジトリ内のAGENTS.mdは見つからなかった。`file-inventory.md` は確認範囲の記録であり、網羅レビューは未完了。

## 環境とベースライン

- SDK 9.0.318、maui-android 9.0.0、Android API 35、build-tools 35.0.0、Microsoft OpenJDK 17.0.20.1、ADB 37.0.1、Python 3.12.14。既存の `/workspace/tooling/env.sh` を使用した。端末なし、エミュレータ未導入、`/dev/kvm` なし。ソフトウェア仮想化の実行可否は未確認。画面取得、Appium、アクセシビリティ、実機性能は未実施。
- `dotnet restore OneRugbyNavi2.csproj` 成功。`dotnet test tests/OneRugbyNavi2.Core.Tests/OneRugbyNavi2.Core.Tests.csproj --no-restore` は248件成功、失敗0、スキップ0。`python3 -m unittest discover -s tests -p 'test_*.py' -v` は10件成功、失敗0、スキップ0。
- `python3 tools/validate_player_catalog.py` は終了コード1、1446選手、27チーム、7485出典、8エラー: アキ・トゥイバイララ、ハンター・パイサミ、ジェームス ロウ、グラント・ウィリアムズ、ジョージ・ブリッジ、マラカイ エナシオ、ジャック・ボーウェン、ドミニク・ロペティの代表歴に、それを主張する出典がない。事実関係の正誤までは未検証。
- Debug `dotnet build -c Debug -f net9.0-android --no-restore`: 成功、警告2、エラー0。CA1422 (Android 35で非推奨API)、XC0022 (コンパイル済みバインディング) が各1。Debug APKを生成。これはビルド内の既定アナライザの結果であり、別途の網羅的静的解析ではない。
- `dotnet list OneRugbyNavi2.csproj package --vulnerable --include-transitive`: SQLitePCLRaw.lib.e_sqlite3.android 2.1.10にHigh [GHSA-2m69-gcr7-jv3q](https://github.com/advisories/GHSA-2m69-gcr7-jv3q)。実際の攻撃到達性は未評価。
- Release `dotnet build -c Release -f net9.0-android --no-restore`: 成功、警告2、エラー0。Release APKを生成。配布用署名は未確認。`dotnet format analyzers tests/OneRugbyNavi2.Core.Tests/OneRugbyNavi2.Core.Tests.csproj --verify-no-changes --no-restore` は終了コード0、診断出力なし。対象はテストプロジェクトがリンクするソースの範囲に限る。
- `git diff --check` 成功 (資料作成前)。10/11互換性評価、クリーン環境での再現手順検証は未完了。

### 現環境での実行方法と再現の限界

`source /workspace/tooling/env.sh` の後、上記コマンドを実行する。`/workspace/tooling/install.sh` はこの環境にあるが、リポジトリ管理外であり初期化後の存在は保証されない。新規環境で実行していないため、これを再現可能な構築手順としては扱わない。公式の [.NET for Android依存関係導入手順](https://learn.microsoft.com/en-us/dotnet/android/getting-started/installation/dependencies) と現環境のスクリプトを基に、バージョン固定、ライセンス、検証、ネットワークと永続化方針を確認したセットアップ手順の作成とクリーン環境試験が必要。

## 事前指摘 R01〜R26 の暫定判定

「条件付き」は示した条件に限る。再現試験や全経路の確認がないものを無条件の不具合とは扱わない。

| ID | 判定 | 根拠・残りの確認 |
|---|---|---|
| R01 | 確認済み・未対応 | `net9.0-android` を維持。MAUI 9のサポート終了は確認済み。次期TFM/API互換性の移行計画は別工程で、今回は変更しない。 |
| R02 | 対応済み・端末未確認 | `MainPage.xaml.cs` のキャンセル・世代番号で古いシーズン結果を捨てる。Android実機のタブ/戻る競合は未確認。 |
| R03 | 条件付き | SQLiteのカテゴリ別失敗では前回成功データを保持。キャッシュがない別シーズンへの切替時に空表示となる挙動は整合性上維持。 |
| R04 | 対応済み・端末未確認 | `TryGetMatchStartJst` が公式時刻をJST(+09:00)へ変換し、カレンダー起動はユーザー操作。OSカレンダー実機は未確認。 |
| R05 | 対応済み | `schedule_snapshots` はカテゴリ別の最終試行/成功/失敗情報を保持。 |
| R06 | 部分対応 | 同期失敗のカテゴリ・理由はSQLiteに保持。旧JSON読込フォールバックは原因を画面へ出さずnull扱いする経路が残る。 |
| R07 | 対応済み | SQLiteのシーズンキーは開始年の固定キー。表示シーズン名の変更に依存しない。 |
| R08 | 対応済み | 選手検索に索引・debounce・キャンセル/世代番号を導入済み。基準性能値は `batch-04.md`。 |
| R09 | 対応済み | 下部ナビゲーションはShellのルートタブ。端末上の戻る履歴は未確認。 |
| R10 | 部分対応 | `MauiProgram` にDB、HttpClient、選手配信/Loader、日程SQLiteを登録。全画面・サービスのDI統一は未完了。 |
| R11 | 対応済み・公開未確認 | v2 manifest/shardのrevision・SHA-256・世代検証とactive/previous復旧を実装。正式配信先の稼働は別工程。 |
| R12 | 対応済み | `ImageBoundsValidator` がPNG/JPEG/GIF/WebPの寸法を読み、最大4096辺/4M画素を適用。1画像8 MiB、チームあたり2枚/16 MiBまで。実端末デコードのメモリ計測は未実施。 |
| R13 | 対応済み | 同日内の時刻順・未知時刻の配置を共通規則とテストで確認。 |
| R14 | 未確認 | XAML/C#スタイル重複の全体棚卸しは未実施。 |
| R15 | 部分対応 | Batch04でページめくり演出を削除。Androidタッチ/ライフサイクルは実機確認なし。 |
| R16 | 対応済み・公式ID意味の検証は残る | `ScheduleFetcher.IsSameFixture` が両方に公式IDがある場合、異なるIDを拒否。曖昧候補も自動統合しない。 |
| R17 | 対応済み | Batch02で得点ペアを混在させない規則と合成テストを追加。 |
| R18 | 対応済み | 中止/延期/順延/取消は得点があっても終了扱いにしない。 |
| R19 | 未確認 | 失敗表示や取得品質ラベルの全経路は未検証。 |
| R20 | 未対応 | `SeasonCatalog` 等に2026固有データ/分岐が残る。次シーズン前に管理データ化と移行テストが必要。 |
| R21 | 部分対応 | `LeagueOneDatabase.InitializeAsync` は同一プロセスでDBサイズ/更新時刻が不変ならseed再比較を省略。変更検知・再試行テスト成功。Android実機未確認。 |
| R22 | 対応済み・端末未確認 | `RankingPage` に明示的な再読み込み操作を設置。 |
| R23 | 部分対応 | 仕様書冒頭に過去判断と現在機能の区別、現在の実装資料への参照を追加。旧要求全体の再整理は未完了。 |
| R24 | 未解決 | テストcsprojが製品ソースを直接リンクする構造は残る。移行はプロジェクト境界とビルド影響の設計後。 |
| R25 | 対応済み | `FetchSeasonAsync` はCancellationTokenを受け、30秒HttpClient上限と世代キャンセルを使用。Player v2 45秒、チーム一覧8秒。 |
| R26 | 部分対応 | `LICENSES.txt` にMicrosoft.Data.Sqlite、SQLitePCLRaw、SQLite native providerの通知あり。法務確認と全間接依存の棚卸しは未完了。旧アプリ名は開発由来の仕様書に残る。 |
## 優先的な次の調査と暫定バックログ

| ID | 優先度 | 対象 | 内容・根拠 | 対応フェーズ | 受入条件 | 状態 |
|---|---|---|---|---|---|---|
| P0-01 | 高 | 依存関係 | Highアドバイザリの影響・修正候補を分析 | Phase 0調査 | 条件と互換性を確認し移行候補を提示 | 未完了 |
| P0-02 | 高 | 選手データ | バリデーション8エラーの一次出典を検証 | Phase 0調査 | 各件の根拠と対応方針を記録 | 未完了 |
| P0-03 | 高 | 開発環境 | クリーン環境向け再現スクリプトを作成・検証 | Phase 0 | 初期状態からテスト・Debug/Release再現 | 未完了 |
| P0-04 | 高 | 試合データ | R16-R18を最小例と自動テストで再現 | Phase 0調査 | 統合・得点・状態の条件を証明 | 未完了 |
| P0-05 | 高 | 全コード | file-inventoryの未確認を対象に網羅レビュー | Phase 0 | 全対象の状態・根拠を記録 | 未完了 |
| P0-06 | 中 | UI | 画面遷移・オフライン・アクセシビリティを確認 | Phase 0 | 可能な実機相当確認と制約を記録 | 未完了 |
| P1-01 | 未定 | 改善全般 | Phase 0レビュー後にChatGPTの承認済み方針を決定 | Phase 1以降 | 方針と受入条件の合意 | 未着手 |

## UIおよびOSSの途中調査

画面: 日程・試合詳細・チーム・選手一覧と詳細・フィルター・ランキング・情報の各実装が存在。日程の読み込み・部分失敗・キャッシュ表示、選手の検索文字変更処理、ランキングのWebView失敗表示を部分確認した。画面構造、遷移、他の空状態、アクセシビリティ、画面サイズ別の評価は未完了。

参考: Android公式の[offline-first指針](https://developer.android.com/topic/architecture/data-layer/offline-first)はローカルデータの即時表示と同期の分離を推奨。[eShop MAUI旧リポジトリ](https://github.com/dotnet-architecture/eshop-mobile-client)はMITでアーカイブ済み、後継はdotnet/eShop。CommunityToolkit [MVVM](https://github.com/CommunityToolkit/dotnet)、[MAUI](https://github.com/CommunityToolkit/Maui)は候補だが、コード構造・対象バージョンの互換性・ライセンス詳細は未調査。FlashScore Composeと他スポーツOSSは未確認。導入を決定していない。


## 統合バッチ06 (2026-12-01)

対象作業ブランチ `codex-work/batch-06`。MAUI 11 / Android API24移行、観戦予定SQLite schema v4/競合保護/backup除外、2027以降のチーム一覧取得一般化、UI obsolete API除去を実施。詳細とテスト結果は `batch-06.md`。C# 349件とPython 21件、Debug/Releaseビルドを確認。player-data v2構造検証は成功するが、代表歴出典不足2件 (ハンター・パイサミ、グラント・ウィリアムズ)、legacy A区分競合3件は未解決。選手の事実データ・正式配信先は変更していない。実機、署名済み配布物、全画面UI、全依存ライセンス棚卸し、R06/R10/R19/R23/R24の残りは未完了。

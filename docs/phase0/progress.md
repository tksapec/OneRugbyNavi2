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
| R01 | 確認済み | [MAUI公式サポート](https://dotnet.microsoft.com/en-us/platform/support/policy/maui): 9は2026-05-12終了。10は2027-05-11、11は2028-05-09まで。実機互換性未確認。 |
| R02 | 条件付き | MainPage.xaml.cs:1040-1043で更新中picker無効化。通常の選択競合には対策あり。別経路と実機競合は未確認。 |
| R03 | 条件付き | MainPage.xaml.cs:185付近以降、通信失敗かつキャッシュなしの場合は一覧を空にする。表示中の旧データを保持すべきかはシーズン整合性を含め要設計。 |
| R04 | 条件付き | MatchDetailPage.cs:496で時刻種別未指定のstartからDateTimeOffsetを作成。日本以外の端末タイムゾーンで差異の可能性。実機未確認。 |
| R05 | 確認済み | MainPage.xaml.csの部分取得時は過去のSavedAtまたは今回時刻を全体に設定。カテゴリ別時刻はない。 |
| R06 | 確認済み | ScheduleCacheStore.cs:139のcatchは原因を区別せずnull。 |
| R07 | 確認済み | ScheduleCacheStore.cs:162-167は表示名をキーに優先。表記変更や正規化衝突時の再利用性は要検証。 |
| R08 | 確認済み | PlayersPage.cs:314,338で文字変更のたび全選手検索。実測上の遅延は未確認。 |
| R09 | 条件付き | PageStyles.cs:140-151で日程へ戻ってから遷移。戻る履歴や状態の実機影響は未確認。 |
| R10 | 未確認 | サービス登録全体、テスト容易性と設計上の必要性の比較が必要。 |
| R11 | 条件付き | PlayerCatalogUpdateModels.cs:12-13のマニフェストはパスと形式バージョンを保持し、データのハッシュ・コミットIDを持たない。取得間の更新時に世代不整合となり得る。再現未実施。 |
| R12 | 条件付き | ImageAssetCache.cs:8,68-80は圧縮ファイルを8 MiBに制限。展開後の寸法やメモリ制限は当該箇所で確認できない。実際のデコード経路は未確認。 |
| R13 | 未確認 | 全フィルター、時刻未定、過去・未来の順序をテストと照合する必要あり。 |
| R14 | 未確認 | XAML/C#双方のスタイルの重複箇所と影響の網羅確認が必要。 |
| R15 | 未確認 | Androidタッチと描画のライフサイクル・実機確認が必要。 |
| R16 | 条件付き | ScheduleFetcher.cs:476-503はIDが異なっていてもチームと日付または節で一致扱いする。異なるIDが独立した試合を意味する場合、誤統合し得る。公式IDの意味と再現は未確認。 |
| R17 | 条件付き | ScheduleFetcher.cs:437-438,514-515は左右得点を個別に補完・更新。片方のみ与えられた場合、異なる時点の得点が混在し得る。 |
| R18 | 条件付き | MatchItem.cs:99は進行中以外で両得点があると終了扱い。提供元が進行中状態を明示しない場合の影響を検証する。 |
| R19 | 未確認 | 詳細ページの失敗条件と品質ラベルの調査が必要。 |
| R20 | 確認済み | SeasonCatalog.cs:22、ScheduleFetcher.cs:190、ScheduleViewModel.cs:296に2026固有の分岐。翌季の影響は未評価。 |
| R21 | 条件付き | LeagueOneDatabase.cs:8,19-38で同時初期化はセマフォにより直列化するが、呼出しごとにseed比較処理を行う。障害・性能影響は未測定。 |
| R22 | 条件付き | RankingPage.cs:21-27,48-55は失敗メッセージを表示するが、同一インスタンスで_loadedがtrueならOnAppearingで再読込しない。WebView側操作等の代替は未確認。 |
| R23 | 確認済み | OneRugbyNavi2_SPECIFICATION_UPDATED.md冒頭は独自選手名鑑を提供しないと記載する一方、PlayersPage.csが存在。仕様変更履歴と正式要件の整合は要確認。 |
| R24 | 確認済み | tests/OneRugbyNavi2.Core.Tests/OneRugbyNavi2.Core.Tests.csprojは製品ソースをCompile Includeで直接リンク。設計上の影響は要評価。 |
| R25 | 条件付き | ScheduleFetcher.cs:110-112,134はHttpClientに30秒のtimeoutを指定するが、FetchSeasonAsyncに外部キャンセル引数がない。 |
| R26 | 確認済み | LICENSES.txt冒頭に旧アプリ名、OneRugbyNavi2.csprojのMicrosoft.Data.SqliteとSQLitePCLRawの項目は同通知に見当たらない。法的な不足の判定と間接依存の棚卸しは未確認。 |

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

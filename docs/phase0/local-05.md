# Local 05 実施記録

実施日: 2026-12-05 (JST)

- 指示書: `docs/codex/local-05.md` @ `e301d8ed3bea298a1a43d761bd1523330468479d` (読取専用)
- 開始: `codex-work/local-04` @ `45b440b268b1f730b6e0200094505d5301e41ffa`
- 作業・保存: `codex-work/local-05`
- 製品基準: `codex-work/batch-20` @ `4086ad91ff2d02b17c60303ada746d1eefc635ca`
- 候補データ: `player-data-review/2026-12-02` @ `55949e0b6ac47d35fecfc2286908eed0f1d4d57c` (読取専用)
- Android: Motorola Edge 40 / Android 15 / API 35 / arm64-v8a / 1080x2400。端末識別子は記録しない。

## 実施結果

U01では、日程カードに年月日・曜日・時刻を表示し、ホーム/日程の実機画面で確認した。例: `2026/12/12 (土) 14:30`。日付未定、曖昧な候補、年跨ぎ、時刻不明の表示をテストした。既存の日程解析・識別・永続化形式は変更していない。

U02では、意味色をCoreの共通paletteへ寄せ、light/darkのrole pairをXAML、Android native color、生成ビューへ同期した。暗色テーマのホーム、日程、チーム、選手、詳細、観戦予定画面を実機表示し、選択状態、本文、注意文、カード、ボタンを確認した。ホームと日程、チーム一覧で試合/チームロゴを表示。候補APK内に31個のteam/logo画像資産を確認し、既存の27チームすべてがbundled logoへ解決する既存テストも通過。ロゴ画像は変更していない。light theme、別画面サイズ、文字倍率、TalkBackは未確認。

U03は、user 0に既存予定がないことを予定一覧画面で確認後、公式fixtureの試合から合成予定を1件だけ作成・削除した。MatchDetail画面からHomeを選ぶとHomeタブの選択表示と本文のMatchDetail画面が不一致となり、Scheduleを選んでも詳細本文が残る現象を再現した。根因は、Shell global routeの`AttendancePlanPage`と、`Navigation.PushAsync`で重ねる`MatchDetailPage`がタブ切替後もtop pageとして残る経路。`AppShell`でこの2ページが現在topの場合に限り、Shell item/section/contentのタブ変更を絶対root routeへ正規化する処理を追加した。通常のBack/pop、他のglobal route、nested routeには適用しない。修正版APKで同じ手順を再試験し、MatchDetailからHomeを選択後にHome内容と合成予定カードが表示されることを確認した。合成予定を予定一覧から確認ダイアログで削除し、空一覧まで確認した。

U04では、公開v2 manifest endpointが404、mainのv1 catalogは同梱catalogより古いことを読み取りGETで再確認した。v1 catalogは1,446選手、revision `2026-11-22`、SHA-256 `19d80770d62135b023534cd07bed7b6615434dc9b05d33331cd25ac4e51f852d`、同梱revisionは`2026-12-01`。現行の古いデータ拒否は維持し、「新しい分割版データは未公開」「従来版は現在のデータより古いため適用しない」「現在のデータを表示」の区別を画面に表示した。実機の選手更新ボタンを一度押したが、新しいremote dataが利用できず一覧は1,446人のまま。全差分の独立reviewで、v2導入済み端末におけるmanifest 404とrevision rollbackが一般通信/検証エラーと同じ表示になるMedium指摘を検出。専用例外と状態文言を追加し、導入済みv2のcurrent/previous envelopeとmarkerが404/rollback時に変わらないテストを追加した。revision rollbackは保存済みv2世代を維持する案内、v2導入後の404は配信先消失と現在表示の維持を案内する。日常端末はv2導入済みcacheを持たないため、この2状態の画面文言は実機ではなく自動テストで確認。選手データ/manifest/branch/URLは変更していない。候補revision11はテスト用の固定SHAデータとしてのみ参照した。

初回Release APKは実機起動時に`PageStyles.TryGetThemePair`の`Color.Equals`で`NullReferenceException`を発生させた。MAUIの未設定view colorをnullableとして扱わず比較していたため、nullを意味色なしとしてreturnするガードを追加した。回帰テストは修正前fail・修正後pass。追加レビューでLowのテスト強度指摘があり、guard returnが`current.Equals`より前にあることも検査するよう補強した。修正版APKの起動後はHomePageが表示され、同じ起動クラッシュは再現しなかった。

## 独立レビュー

GPT-6 Luna / Lowの独立レビューを実施。全差分の初回レビューではCritical/Highなし、Medium 1件 (U04のv2 404/rollback状態分類)。指摘を専用例外・文言・cache不変テストで修正し、同じレビュー担当が再レビュー。Medium以上の未解決指摘なし。テーマnull修正にCritical/High/Mediumなし。初回テストがsource stringの存在のみを見ていたLow指摘は、null guardの順序を確認するassertに改善した。U03のroot route正規化にCritical/High/Mediumなし。レビューではShell event cancellation/reentrancy、対象ページとroot route限定、Back/pop除外、その他ページへの非適用を確認。MAUIの実イベントを使う自動integration testはないが、修正版の同じtab-switch経路を実機で確認した。

## 検証

- C#全suite (候補revision11): 513 passed / 0 failed / 0 skipped。U04 review finding修正後。
- Python unittest: 29 passed / 0 failed。
- .NET Android Debug clean/build: 0 warning / 0 error。専用.NET 11.0.100、Android SDK API37/build-tools37、JDK17、単一MSBuild node、process-only `DOTNET_GENERATE_ASPNET_CERTIFICATE=false`。
- Release publish: 成功。最終APK SHA-256 `A3891720C74EC62F0B9B0A74B7443EC85AD6D8F8508540FE8020A063D2CA1725`, 31,936,804 bytes。publish copyおよびuser 0 installed base APKとhash/size一致。v2 status修正を含む署名・metadata検査結果は`local-05-acceptance.md`に記録。
- catalog v2 validator: revision11、1,451 players、27 teams、27 shards、representative-history source gaps 0、legacy conflict 0。
- bundled v1 catalog validator: 既知の出典不足2件のみ、追加エラー0。データは変更していない。
- `dotnet format analyzers --verify-no-changes`: 最終ソースで0 exit / workspace load warning 1 (詳細レベル設定案内のみ)。脆弱性スキャン4 projectでvulnerable packageなし。
- 証明書storeと既存debug keystoreはLocal03 baselineと同じfingerprints/metadata。証明書を生成・削除していない。

## 未完了・制約

U03タブ遷移は、U04 review finding修正前のAPK (SHA-256 `9874052C036F673E6E4152E5082968FBCD3D3A7CE549F3339F79750E24A82814`) で同条件の実機確認済み。U04分類修正後の最終APK (SHA-256 `A3891720C74EC62F0B9B0A74B7443EC85AD6D8F8508540FE8020A063D2CA1725`) はuser 0へinstallし、installed base APKのSHA一致とアプリprocess起動を確認。端末がロック/スリープ画面に戻ったため、最終APKの画面表示までは目視できなかった。U04の導入済みv2 404/rollback表示は、端末にそのv2 cacheがないため自動テストのみで確認。タブ遷移後のBackスタック詳細、light theme、文字倍率/TalkBack、全受入A01-A15の網羅は別途受入表のとおり。GitHub Actions、PR、merge、release、正式配布は行っていない。

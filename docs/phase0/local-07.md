# Local 07 実施記録

実施日: 2026-12-05 (JST)

- 指示書: `origin/codex-instructions:docs/codex/local-07.md` @ `994fcf04a0225d2360c3470ef8037db2f223ef4f` (読取専用)
- 開始: `codex-work/local-06` @ `9c0d7f6931176fb0d98b61dafa93b6328a57784b`
- 作業・保存: `codex-work/local-07`
- 実機: Motorola Edge 40 / Android 15 / API 35 / arm64-v8a / 1080x2400 / density override 446 dpi / font scale 1.0。user 0のみ。
- 専用環境: .NET SDK 11.0.100 / workload 11.0.100.1 / MAUI 11.0.10 / JDK 17 / Android SDK API 37 / build-tools 37.0.0。
- 証拠: `C:\Users\e1399\AppData\Local\Temp\OneRugbyNavi2-Local07-evidence`。画像・診断traceはGitに含めない。

## U03 根因と修正

Local06の最終APK画像では、Homeタブが選択表示なのに試合詳細本文が残ることを確認した。Local07の診断APKでは、Moreの観戦予定詳細からHomeを選んだ操作のShell traceが次の順序になった。

1. 元の`ShellSectionChanged`は`current=//MorePage/AttendancePlanPage/<MatchDetail>`、`target=//HomePage`、`CanCancel=True`、guard=falseで開始。
2. `CurrentPage`は`MatchDetailPage`、root候補は`//HomePage`。`Cancel()`はtrueを返した。
3. 元イベントの完了前に、guard=trueの新しい`ShellSectionChanged`が開始。
4. その後に`Navigated`が発火し、`//HomePage`がCurrent routeになった。

つまり、キャンセル直後にイベント内から`GoToAsync`を開始する再入が、ネイティブタブ選択と表示ページがずれる競合点だった。traceはmain thread上で両遷移を同一操作列として記録した。診断時のstack読取処理はイベント中に`NullReferenceException`となったため、その例外型を残し、top page型とquery/fragmentを除いたShell routeで照合した。fixture名、query、座席、メモ、個人情報は記録していない。

`AppShell.OnNavigating`で元イベントをキャンセルした後に`Task.Yield()`でUIイベント処理へ制御を返し、その後にのみroot routeの`GoToAsync`をawaitするよう変更した。固定delay、retry、全stack消去は追加していない。正規化中のguardはroot遷移完了まで維持する。遷移失敗はDebugログへ記録し、選択タブを開けなかった旨を画面通知する。通常のPush/Backや対象外ページは既存のままにした。

## U02 テーマ配色

`PlayersPage.ShowFiltersAsync`と`ShowPlayerAsync`で`NavigationPage`に設定していた固定のSurface/Navy色を除去した。両方とも`Resources/Styles/Styles.xaml`の暗黙`NavigationPage` styleに委ねる。共通styleはLightで`AppSurface`/`AppNavy`、Darkで`AppSurfaceDark`/`AppNavyDark`を使う。

最終APKのDark modeで選手絞り込みmodalと選手詳細modalを開き、上部領域が暗色画面と一致することを確認した。Light modeの実機確認は端末のシステムテーマをユーザーが切り替える必要があり、依頼済み・未確認の間は未完了として扱う。システム設定は変更していない。

## 実機回帰・ロゴ・データ保全

診断traceでLocal06の不一致経路を特定後、診断コードを完全に除いた最終APKを再生成・再インストールした。最終APKでは、More→観戦予定→試合詳細→Homeを3回繰り返し、毎回Homeタブ選択とHome本文を確認した。Schedule上の通常試合詳細→Homeも確認した。Moreの合成試合詳細からScheduleを選んだ場合、Schedule自身のstackにある別fixtureの詳細へ切り替わり、More側の合成試合詳細は残らなかった。Backは試合詳細→観戦予定一覧→More rootへ1操作ずつ戻ることを確認した。Home/Schedule/Teams/Players/Moreのタブ選択と各sectionの表示内容、同一Scheduleタブ再選択も確認した。

合成予定は画面上で空一覧を確認してから1件のみ登録した。最終回帰後、確認dialogでその1件だけを解除し、予定一覧の空表示を確認した。既存のお気に入りは残り、Homeに花園近鉄ライナーズとレッドハリケーンズ大阪のlogoが表示された。既存データ、DB schema、他profileには触れていない。

最終APKのHomeお気に入り、Scheduleの日程カード、Teams一覧、MatchDetailで表示範囲のteam logoを目視した。空枠・破損表示は見つからなかった。Teams画面では複数club logoを確認し、27-team resolver testsは全suiteに含まれる。全画面・全cache故障条件の画像fallbackまでは検査していない。

## 検証

- C#全suite: 512 passed / 0 failed / 1 skipped / 513 total。skipはcandidate player data distribution validator。
- Python unittest: 29 passed / 0 failed。
- `dotnet format analyzers --verify-no-changes`: exit 0。workspace load warning 1件。
- 脆弱性検査: app/Core/Infrastructure/testの4 projectでvulnerable packageなし。
- Debug clean build: 0 warnings / 0 errors。
- Release publish: exit 0。ILLinkからpublish後の実行テストを促す一般noticeあり。最終APKで実機起動・回帰を実施。
- 最終APK: `bin/Local07Final/OneRugbyNavi2-v1.0.0.apk`、32,620,970 bytes、SHA-256 `B3658C588AE60378340E34E38B5B331877610CE77D383C429496AA609767DA2F`。
- package/version/API: `com.tksapec.onerugbynavi2`, 1.0.0 / code 10000, min API 24, target/compile API 37。ABIはarm64-v8aとx86_64。
- APK署名: 既存debug signer `9a1d8803e3cbb684d32692f2a246a9f8d63f17350855c405e63f56c736bfe8bc`。LICENSES.txtは26,425 bytes、SHA-256 `146eda24abf115f7839547c6f23737cb8e4e5421c2593e42bd713ee29bf8467c`。
- user 0 installed baseとAPK artifactは、再インストール後にSHA-256/size一致。
- 証明書storeは2件のまま。既存debug.keystore SHA-256 `C573D3A1E21D5D1F656114393370F7F6DE02A660A8E9D9CBBF4A5FC16F241234`。証明書生成・削除なし。
- GitHub Actions、PR、main統合、正式releaseは行わない。

## 独立レビュー

GPT-6 Luna / Lowで独立レビューを実施。AppShellの対象ページ/root判定、cancel後のyield、guard lifetime、非同期例外処理、およびPlayersPageの暗黙NavigationPage styleを確認し、指摘なし。レビュー担当は実機・ビルドを行っていないため、実際のnative tab/body同期は本書の最終APK実機記録で別に確認した。

## 残件

- A04/A11/A15等、fault injection・migration・WAL/power-loss試験は今回の端末通常操作に含めない。
- A12のLight mode確認、拡大文字/TalkBack/別画面サイズは未完了。
- U04のv2配信未公開・legacy data source gapは既往Local05/06の残件として維持。選手データや配信branch/URLは変更していない。
- 正式署名・配布・main統合は未実施。

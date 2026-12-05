# Local 07 — Shell実機不整合の根因修正・配色残件・最終APK再受入
2026-12-05
開始: codex-work/local-06 / 9c0d7f6931176fb0d98b61dafa93b6328a57784b
作業・保存: codex-work/local-07
製品/test基準: codex-work/local-05 / d7aed62f8209a026ce027ab7793aa3507c0000a2
main: ef71554180084bbbecc5575c14581e7a434b8f1c
選手候補（読取専用）: player-data-review/2026-12-02 / 55949e0b6ac47d35fecfc2286908eed0f1d4d57c

## 0. 方針・権限
Local06は資料2件のみ追加。Local05最終APKでU03が再現し、High/受入blocking。Local05の対策を成功済みと扱わない。U02の選手詳細modal白いbarも残件。U01の日付/ロゴ、U04の未配信/旧v1拒否、観戦予定保全は確認範囲で維持。今回、実機原因調査、最小修正、テスト、独立レビュー、指摘対応、最終build/APK、許可された実機回帰、累積受入判定まで一括で実施する。途中承認を小分けにしない。実機/承認の待ちが生じた場合は独立作業を継続。修正できる根拠が得られない場合は未解決として明記。不要な全面監査、機能追加、全面UI再設計、SDK/依存更新、全性能ハーネス/coverage目標追求はしない。
原則GPT-6 Luna・推論強度「低」（Low/軽）。ユーザー明示指定なしに変更しない。Superpowersを実使用: using-superpowers、systematic-debugging、receiving-code-review、writing-plans、test-driven-development、executing-plans、requesting-code-review、verification-before-completion。実機結果とhelper testを区別。今回の独立reviewはShell実イベント、stack所有、async排他・例外、保存状態、theme適用・テスト強度を重点にし、指摘が成立すれば同Batchで修正・再検証。モデル/skill/独立review実績を記録、確認不能を断定しない。前回対策が実機で失敗しているので推測による条件追加を繰り返さない。複数の根因検証をまとめた一つの工程だが一度に複数仮説を変更しない。3回以上の根拠ある対策が失敗した場合はアーキテクチャ見直し案と実測を提示し、無限に修正しない。
開始時AGENTS.md（存在時）、status/branch/HEAD/remotes、未commit/未追跡、worktree/workflowを確認。隔離worktree、指示書branch参照のみ、既存作業破棄/reset --hard/git clean/force checkoutは禁止。参照 docs/phase0/local-06.md、local-06-acceptance.md、local-05.md、local-05-acceptance.md、ui-color-guidelines.md、local-01-acceptance.md、local-03.md、current-specification.md、local-codex-handover.md。
今回の許可repo変更はU03のnavigation関連と診断、U02のmodal共通配色、以下の条件付きUX明確化、関連test/仕様/検証資料のみ。選手データ/manifest/shard/配信branch/URL、DB schema/識別キー、依存/SDK/権限/version/署名、既存データ変更なし。U04の配信問題を無断公開で解決しない。追加不具合は報告し、重大な直接関連問題以外は別承認。main統合/配布/正式署名なし。

## 1. U03 High — 事前計測と根因確定（必須）
Local06実測（最終APK SHA-256 A3891720C74EC62F0B9B0A74B7443EC85AD6D8F8508540FE8020A063D2CA1725、31,936,804 bytes、user0 installed baseと一致）: Home→観戦予定一覧→「試合詳細」→Home選択でHome tab選択表示だがMatchDetail本文が残る。Home再選択/Schedule切替も同様。Teams/Playersでは遷移したがMore選択とAttendancePlan本文の不一致も1回観察。BackでAttendancePlan→Home。クラッシュ/データ損失の観察なし。証拠33-uat-home-tab-repro.png、25-detail-from-plan.png、26-home-from-detail.png、28-schedule-from-detail.png、44-more-tab-stale-attendance.png はGit外のLocal06 evidenceにあり、必要に応じローカルで照合（人物・実ユーザー情報を外部転送しない）。
コード照合済み:
- AppShell.xaml: 5つのShellContent直下のTabBar、Route HomePage/SchedulePage/TeamListPage/PlayersPage/MorePage。AppShell.xaml.cs: global route AttendancePlanPage/RankingPage/InfoPage、OnNavigatingがsourceをShellItemChanged/SectionChanged/ContentChangedに限定、CurrentPage型名を2ページに限定、BottomNavigationRoute.GetTabRootAfterPushedPageの完全一致root route、CanCancel/Cancelをgateとしasync voidでGoToAsync(root, false)。
- Core/OneRugbyNavi2.Core/BottomNavigationRoute.cs: target.Trim().TrimEnd('/') と //HomePage等の完全一致のみ。BottomNavigationRouteTests.cs: 人工的なroot文字列と型名の対応だけで実Shell stack/eventを検証していない。
- HomePage.cs L55/L194、MorePage.cs L11、AttendancePlanPage.cs L120、MainPage.xaml.cs L1001: global GoToAsyncとNavigation.PushAsync混在。MatchDetailPage.ToggleAttendancePlanAsyncはC18のfixture/updatedAt照合を保持した条件付き解除を実装。PageStyles.WithBottomNavigationは既存Shell TabBarへの互換wrapper。
現時点の根因は未確定。仮説: 実際のrouteが暗黙の階層/登録routeを含み完全一致しない、同一tab再選択でイベントが発火しない、CurrentPage取得時点が切替前後で違う、source/CanCancel/Cancelの条件が成立しない、cancel直後の再入GoToAsyncとnative選択反映の順序、別sectionの保持stack、modal/stackとの責任不整合。どれもログを取る前に断定しない。
### A. RED/実機計測
- 旧最終APK/同端末の既往再現を照合。現行を再実行できるなら合成予定1件で再現し、正しい旧APK hash、操作順/表示、期待/実結果を記録。旧APK上で得られない内部値は診断用buildで取得。
- 診断用変更は機能挙動を変更せず、限定したローカルtraceとする。AppShell Navigating/Navigated、必要なOnAppearing/Disappearing、Shell.CurrentState.Location、CurrentItem/CurrentItem.CurrentItem/CurrentPage、target/current route、source、CanCancel/Cancel結果、normalizing flag、sectionごとのstack/page型（route query/fixture名/座席/メモ/個人情報は記録しない）、UI/main thread、operation sequence/timestamp、GoToAsync開始/完了/例外を記録。native bottom tab選択と実際の本文の目視/automationも対応付ける。ログは試験アプリのみ。実機Android15/API35で失敗経路(Home/Moreの観戦予定→詳細→Home/Schedule)、成功経路(Teams/Players、通常Back、Schedule直接詳細)を比較。1操作のtraceからどの境界で不一致が生じるか判定。連続操作と同tab再選択も確認。
- 公式MAUI 11 docs https://learn.microsoft.com/ja-jp/dotnet/maui/fundamentals/shell/navigation?view=net-maui-11.0 を参照。実際に導入されたMAUI version/packageに対応する公式dotnet/mauiソースのShell/ShellSection/ShellNavigationManager/Android bottom navigation handler等を必要範囲で確認し、route生成・stack・イベント契約を照合。最新mainの挙動を固定版に当てはめない。Cancel/deferral中にGoToAsyncを再入できると仮定しない。診断用buildと最終buildのhash/署名/実施内容は区別。
- 実機で失敗する条件をテスト可能な形に切り出す。実際のroute形状、イベント順、source、stack状態など実測の値を使う。MAUI device/integration testが可能な既存手段であれば優先し、追加framework/依存の無断導入は不要。実機再現手順自体もRED証拠。単なるソース文字列存在assertや既存の人工routeだけを成功基準にしない。
### B. GREEN/修正
- 計測で確定した原因だけに対策。例: route解決は実Shell階層/section identityに基づく一意のroot解決、遷移責任を一貫させる、native選択と実際のstackを同期させる。特定案を先に強制しない。正規化のための遷移を行うなら元イベントの完了・排他・再入・キャンセル・例外を扱い、fire-and-forget/async voidの未観測例外を残さない。UI thread上の適正なlifecycleとstack状態を確認。必要に応じLocal05の失敗した補正を置き換えるが、無関係なrouteまで広げない。固定delay/無限retry/全stack無条件clear/例外握り潰し/タブ非表示だけで不一致を隠す対策は禁止。
- 受入条件: 5タブの選択表示と本文の所属が一致し、特に観戦予定/試合詳細から明示的に別タブを選択した場合に遷移先が表示される。Home/Scheduleのrootを選んだつもりなのに古い詳細が残らない。元の同tab再選択は意図したroot/back動作を明確にする。通常のBack/popで詳細→予定一覧→元のタブへ戻る経路、通常の試合詳細/選手詳細modal/フィルタ/ランキング/情報ページ、スクロール/検索/絞込を不必要に破棄しない。詳細の識別・観戦予定C18条件付き更新/削除・ユーザー明示操作の意味を維持。日程候補の自動更新と保存状態の非同期競合を悪化させない。
- 再現失敗→修正後同条件成功を実機で示す。少なくともHome/More両起点の予定一覧→詳細、Home/Schedule/Teams/Players/More選択、再選択、Back、連続タブ操作、通常Schedule→詳細、解除/キャンセル、解除後一覧とHome状態。実行可能範囲で各主要失敗経路を3回以上、選択表示/本文の一致を毎回記録。新しい問題が出たら根因に戻る。不要な診断コードを最終artifactから除く（恒久traceを残す場合は最小・個人情報なし・通常無効）。診断コードを削除した最終APKで再度同じ経路を実測する。最終APKが画面ロックで未目視なら未解決扱いを維持。中間APKの成功を最終合格に転用しない。

## 2. U02 — modal上部バーのtheme統一（根拠確定）
PlayersPage.cs L554〜574 ShowFiltersAsync とL640〜646 ShowPlayerAsyncの両方が new NavigationPage(...) { BarBackgroundColor=PageStyles.Surface, BarTextColor=PageStyles.Navy }。Resources/Styles/Styles.xaml L426〜430のNavigationPage implicit styleはAppThemeBindingのlight Surface/Navyとdark SurfaceDark/NavyDark。固定local valueがstyleを上書きするため、dark画面でも白背景/濃色文字となる。PlayerDetailPage.csはmodal close toolbar、PlayerFiltersPageも既存の操作を維持。
- 固定値の上書きを除去し共通NavigationPage styleを利用することを第一案。実MAUI環境でstyle適用が確認できない場合は同一roleのSetAppThemeColor等を共通helperへ限定使用。light #FFFFFF/#10233F、dark #192A40/#D8E7FB。toolbar文字/icon、close/back、選手詳細タイトルの長文、filter画面の操作、theme切替/開き直しを確認。公式 https://learn.microsoft.com/en-us/dotnet/maui/user-interface/system-theme-changes と既存styles参照。
- 他のmodal/navigation bar固定色は実際の利用箇所を確認し、同じ原因が成立するもののみ修正。Shell/native status bar/ロゴ色は無関係に変更しない。PageStyles/UiSemanticColorsの既存role pairを保持。dark/lightの実画面と必要contrast、操作領域/折返しを確認。実機前後差の証拠がない場合はsource/testと区別。source assertだけでは描画の成功証明にならない。
- Local05でnull-color起動crashがあったため、初回/再起動、動的生成ビュー/未設定colorの既存ガードを回帰。

## 3. 条件付きUX明確化 — お気に入り全division表示
Local06記録ではお気に入り表示中、D1タブ選択表示なのにD2試合を表示。MainPage.xaml.cs L878〜885のShowFavoritesAcrossDivisions=trueは意図した全division表示、division選択処理でfalseに戻る経路（L429〜448）等を確認。現状仕様は維持する。ユーザーが誤解する視覚状態が再現する場合のみ、scope summary/選択表示の最小改善（例: 「お気に入り・全ディビジョン」等）を行う。明示していないD1限定フィルタを強制しない。既存お気に入り・division選択・スワイプ・filter/clear/next matchを維持。変更不要なら根拠を記録。本項はU03より低優先であり、不必要な追加ビルドや大規模仕様変更は避ける。

## 4. 実機・環境の許可と効率
Local06と同じユーザー指定端末user0、Android15/API35/arm64-v8a/1080x2400/density446/font1.0が基準。実行時に確認。前回端末に追加profileが存在したことを考慮。ユーザーが今回の指示で同端末への診断用・修正済み最終APK上書き、および共有package code更新が他profileにも及び得る影響、合成データ通常操作を明示許可した場合に限り、各APKのhash/署名/package/version/API/ABI/既存状態を個別に照合してadb install -r --user 0を実施できる。今回の目的に必要な診断用と最終APKのみに限定し、再試行も実測に基づく。旧許可を自動継承しない。debug signerが前回 9a1d8803e3cbb684d32692f2a246a9f8d63f17350855c405e63f56c736bfe8bc と一致、versionCode10000維持、適合端末・同package確認。異なる場合は上書き停止。追加profileのUI/dataにはアクセスしない。端末ロック解除/USB debugging承認/テーマ/文字倍率/TalkBack/機内モードの切替はユーザー本人。ロック回避・自動設定変更なし。画面がlockした場合はユーザー操作が必要なことをまとめる。
合成予定は既存予定がないfixtureを選び1件のみ作成、座席/メモ/観戦済み/シーズンチケットを設定し、通常再表示・終了再起動（PID同一ならprocess recreationではない）・日程通常更新の可能範囲で保持確認。終了時は自分の合成予定だけUI解除、既存予定/お気に入り維持。DB直接操作/実データ抽出/pm clear/uninstall/cache削除/障害注入/他profile操作/外部送信/正式公開禁止。端末上で個人情報を含まないtrace/画面証拠のみローカル保持、Gitに画像や生ログを入れない。
既存専用.NET11.0.100/workload11.0.100.1/MAUI11.0.0/package11.0.10/JDK17/API37/build-tools37.0.0/platform-toolsを再利用。全dotnet起動前 process限定DOTNET_GENERATE_ASPNET_CERTIFICATE=false。証明書store/既存debug keystore事前事後照合、生成/削除/trust/正式鍵探索禁止。SDK再導入や永続設定変更なし。診断buildは必要最小限のincrementalでよい。個々の仮説ごとに全suite/clean Debug+Releaseを繰り返さない。独立review後の最終コードで全suiteとclean buildをまとめて実施。実機接続不能/許可不足なら配色・test可能範囲を進め、U03根因不明のまま推測修正しない。

## 5. 最終検証・APK
最終コードでC#全suite（基準513/0/0、revision11候補統合test含む）、Python29、analyzer、4project NuGet direct/transitive脆弱性検査。選手データ/validator不変ならLocal05以前の両v2 validator実績をblob一致で再利用可、必要時再実行。既知v1出典不足2件・v2未公開は残件。実施と既往を区別。日程日付/年跨ぎ/曖昧日、ロゴ27、選手更新分類/C19/C20/C21、観戦予定C18、Windows SQLite cleanup、.gitattributes維持。新規test数やskipを記録。coverage/全性能ベンチマーク不要。
独立review後の隔離clean Debug buildとsingle-node Release publish（-m:1 -nodeReuse:false -p:UseSharedCompilation=false、SDK/JDK path明示）。最終製品/test SHAと最終doc commitの差分照合。APK実在path、versioned copy、size/hash、applicationId com.tksapec.onerugbynavi2、1.0.0/10000、min24/target37/compile37、arm64-v8a/x86_64、既存permissions/backup除外、debug signer、LICENSES 26,425 bytes/hash146eda24abf115f7839547c6f23737cb8e4e5421c2593e42bd713ee29bf8467c、app/Core/Infrastructureの変更済みassembly→linked assembly→両ABI assembly-store→APKを確認。過去APKや診断APKを最終成果としない。最終APKのinstalled base hash/size一致後にU03実機RED/GREEN同条件回帰を実施し、U01〜U04、ロゴ、観戦予定、全主要画面、dark/light modalを確認。U03が最終artifactで再現するなら受入blockingのまま。最終APK目視なしを成功扱いしない。途中の実機成功を最終artifactへ流用しない。
Local06受入のA01〜A15を累積更新。A02の本来のstale fixture保護とU03タブ不整合を区別、A03の5カテゴリ同code試験とD1/D2/D3表示を区別。A04/A09障害注入、A11移行/backup/restore、A15 WAL/電源断は別隔離環境。A12 light/拡大文字/TalkBack、A13簡易測定はユーザーがまとめて手動操作可能な範囲で実施し未確認を明記。今回の最優先ゲートはU03/U02と通常UI回帰。全受入未実施をPASSにしない。性能測定のための強制停止/設定変更なし。

## 6. 記録・Git・完了条件
docs/phase0/local-07.md、local-07-acceptance.md、必要に応じui-color-guidelines.md/current-specification.md/関連引継ぎを更新。U03の具体的根因（失敗/成功のevent/stack比較）、仮説の採否、RED/GREEN、実測回数、最終artifact証拠、U02修正箇所/実画面、UX条件付き判定、独立reviewと修正、全test/build/APK、A01〜A15の累積と残件を記録。Local06の過去記録は履歴維持。実機でしか確定しないことを静的レビューで保証しない。正式配信/選手事実確認/v1出典不足/正式署名・配布権/main統合は別工程。次工程は重大なnavigation不具合が解消したかにより判断する。
本指示をユーザーが渡した場合、固定開始SHAを祖先とするcodex-work/local-07への通常commit/pushのみ許可。同名branchがあれば既存変更を保護。main、Cloud、Local01〜06、codex-instructions、選手候補/配信branchを変更しない。force push/merge/PR/release/GitHub Actions起動/外部送信禁止。workflowがpush起動する場合は保留。秘密/PII/端末serial/実データ/鍵/SDK/APK/画像/巨大ログをcommitしない。git diff --check、staged check、保護branch/data blob不変、検証対象と最終commitの対応、remote SHA一致、clean確認。
日本語で原因と修正結果、最終APKの実機証拠、全検証、未確認/残件、Superpowers/モデル、commit/remote SHAを報告して停止。追加Batch/正式配布/main統合/選手公開を独断で開始しない。

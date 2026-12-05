# Local 05 — 実機指摘の一括改善・再検証
2026-12-05
開始: codex-work/local-04 / 45b440b268b1f730b6e0200094505d5301e41ffa
作業・保存: codex-work/local-05
製品基準: codex-work/batch-20 / 4086ad91ff2d02b17c60303ada746d1eefc635ca
直近検証済みtest source: 20af529656d14940bc1077a9dafaf62d5848c032
main: ef71554180084bbbecc5575c14581e7a434b8f1c
選手候補（読取専用）: player-data-review/2026-12-02 / 55949e0b6ac47d35fecfc2286908eed0f1d4d57c

## 0. 方針
Local04は実機の一部確認のみ完了。全A01〜A15合格ではない。ユーザー指摘の試合カード年月日表示、UI配色統一を改善する。A02の予定解除後の画面残留疑い、A06の選手更新失敗も同じBatchで原因調査し、確定したコード上の問題を必要最小限修正する。原因調査・実装・テスト・独立review・指摘修正・最終build/APK・許可範囲の実機回帰確認・記録を一括実施。個々の作業で承認待ちにしない。重大な仕様変更、未許可の端末操作、公開/配布、データ変更だけ別承認とし、独立して可能な作業を続ける。全面監査/全面UI刷新/性能ハーネス/coverage目標追求/依存更新は不要。
原則GPT-6 Luna・推論強度「低」（Low/軽）。ユーザー明示指定なしに変更しない。Superpowersを実使用し、using-superpowers、receiving-code-review、systematic-debugging、writing-plans、test-driven-development、executing-plans、requesting-code-review、verification-before-completionを必要に応じ適用。ユーザーが提示した改善要求を受入基準とし、追加の対話gateを乱用しない。独立reviewは今回の差分、特にtheme/画面遷移/選手更新の信頼境界・データ保全を重点確認。設定/skill/実施証拠を記録し、実際に確認できないモデルを断定しない。
開始時AGENTS.md（存在時）、status/HEAD/remotes/未追跡・未commit/workflow、既存作業を確認。隔離worktree。指示書branch参照のみ。reset --hard/git clean/force checkout等で既存変更を破棄しない。参照 docs/phase0/local-04.md、local-04-acceptance.md、local-03.md、local-03-acceptance.md、local-01-acceptance.md、current-specification.md、cloud-completion-assessment.md、local-codex-handover.md。
許可範囲は以下4課題の製品UI/関連コード、テストと関連仕様・検証資料。選手データの事実/出典、manifest/shard/配信branch/URLの変更、依存/SDK/version/署名/権限の変更、データ削除・公開は禁止。ユーザーの明示指示を優先する。

## 1. U01 — 各試合カードに年月日・曜日・開始時間（必須）
ユーザー:「日程メニューで開いたとき、各試合について節と開始時間は表示されますが年月日が表示されないのでわかりにくい」。
確認済み: MainPage.xaml L264〜294 はGroupHeader DateLabelとカードのRoundTimeCompact（節・開始時間）。Core/OneRugbyNavi2.Core/MatchItem.cs DateTimeCompact/RoundTimeCompact、MainPage.xaml.cs L959〜968のGroupBy MatchDate、ScheduleDateGroup.cs、ScheduleSemantics.TryGetMatchDate（L43〜64）、ScheduleViewModel.TryGetMatchDateを確認した。既存のグループ見出しが実機で正しく描画されるかも確認するが、カード単体で日付が分かることが必須。
- 各試合カード上部に年月日・曜日・キックオフを、例「2026/12/12 (土) 13:00」のように一目で分かる文字サイズ/太さで表示。節とカテゴリは別の短いラベルとして維持。必要なら日付と時間を2行にし、既存Wrapを活用。日付見出しを残す場合も冗長さを抑えるが、各カードの日付を省略しない。スクロール位置に依存しない。
- ScheduleSemantics.TryGetMatchDateに基づく表示専用property/helper。シーズン開始年と日本時間の既存契約を使用し、2026-27の12月は2026年、1月は2027年。曜日は確定日からja-JPで算出。既存年月日が正しい場合は尊重し、日付未定/複数候補/or/範囲/不正日付は元の情報または「日付未定」を保持。時刻未定/欠落は開始時刻未定と識別。解析できない日付を推測で単一日にしない。JSTと端末timezoneを混同しない。
- 既存のMatchDate/SeasonStartYear/日付解析・ソート・フィルタ・観戦予定識別キー・SQLite/JSONの永続化を壊さない。表示専用プロパティをserializeする場合の影響確認。現行RoundTimeCompactを他画面で使う場合の互換性確認。不要なschema変更なし。
- D1/D2/D3/Replacement/Other、過去/今後/終了/中止・延期、長いチーム名、結果非表示、ロゴ操作、詳細遷移、次の試合へ/検索絞込を維持。年月日/曜日/時刻の単体テスト（年跨ぎ、閏日、明示年、未定/複数候補、時刻欠落、端末locale差）を追加。既存日付テストと重複しない。実機で日程各カードと日付グループ、スクロール中の表示、狭い画面/文字拡大を確認。

## 2. U02 — アプリ共通の配色・ラベル統一（必須）
ユーザー:「ラベルなどの色使いが統一されていない感じがする」。
既存配色を生かし、一貫したsemantic roleへ整理する。PageStyles.csとResources/Styles/Colors.xaml/Styles.xaml、AppShell.xaml、Android native theme/colors、MainPage XAML/code-behind、HomePage/MatchDetailPage/AttendancePlanPage/TeamListPage/PlayersPage/PlayerFiltersPage/PlayerDetailPage/MorePage/InfoPage/RankingPage等のアプリ内画面と共通UIを確認。生のColor.FromArgb/Colors.*、XAML resource、既存PageStyles role、dynamic/generated content、CollectionView template、AppThemeBinding、selected/unselected/disabled/pressed/loading/errorを一覧化し、同じ意味のラベルが違う色になっている理由を調査する。PageStyles.ApplyThemeToViewは全LabelをDarkText、全BorderをSurface/DarkSurface・Stroke/DarkStrokeに設定するため、本来のchip・status・warning・logo等の役割が消える可能性がある。実際の背景/文字の組合せを確認し、再呼出で意図したroleが消えないようにする。
基準（既存値を基本とする。必要な微調整は理由を記録）:
- Primary #0057B8: 主要操作、選択、リンク。強い青背景上の文字は白等、必要なcontrastを確保。
- Navy #10233F: 見出し/タイトル。Text #172033: 本文/チーム名。Muted #667085: 補足/会場/日時等（日時の重要度に応じNavy/Textも可）。
- Chip #EDF3FF: 補助操作/選択補助/カテゴリタグ。背景 #F5F7FB、Surface #FFFFFF、Stroke #E5EAF3。強調色を乱用しない。
- Success: #E8F5E2 / #2E7D32 等。試合終了/正常。Warning: #FFF8E6 / #7A4E00 等。未定/延期/注意。通信失敗/中止/重大エラーは明確なsemantic role、必要ならerror用pairを追加。色だけで状態を伝えない。試合得点表示/カテゴリ/状態が画面ごとに異なる意味を持たないようにする。
- Dark palette: 既存AppBackgroundDark/AppSurfaceDark/AppTextDark/AppMutedDark/AppStrokeDarkを活用。背景・文字・境界を対で設計。status/selected/primary chip等の必要なdark roleも明示する。主な通常文字はcontrast 4.5:1以上を目安、大きい文字3:1、操作・状態の必要な識別3:1。実際の使用組合せで計算/確認。未確認の全要素を適合済みと断定しない。
- 色の情報源を整理し、共通roleを再利用。XAML/C#重複定義が必要な場合は同じ意味/値の同期方法を明記。既存themeの再帰的全上書きに頼らず、各roleに対応するlight/darkを保持し、動的に生成されたラベル/カード、virtualized templates、テーマ切替/再表示でも適用されるようにする。プラットフォーム/バインディング動作を確認し、アプリ全体の大規模抽象化を避ける。チームロゴ・公式画像・固有チームカラー・ブランドを勝手に変えない。
- 現行の画面階層、5つのTab、全機能、データ/検索/更新、文言の意味を維持。日程日時以外は色・視認性に必要な最小変更。色合わせのためボタン/文字を小さくしたり、重要なエラー・情報を隠したりしない。48dp等の既存操作領域を維持。
- 主要画面/状態に対する使用role表を記録。可能な範囲のstatic tests（resource存在、semantic role/contrast等）、build/analyzer、実機light/darkの画面確認。端末のテーマ/文字倍率/TalkBack変更はユーザー手動操作または明示許可がある場合のみ。狭い画面/長いラベル/大きい文字、日程カード日時とステータス折返し。代表的画面の匿名化証跡をローカルに保持し、Gitには画像や個人情報を載せない。以前のLocal04画像は削除済みなので比較用の実測画像が無いことを明記し、必要に応じ現APKのbaselineを取得。確認できないテーマ/サイズは未確認とする。

## 3. U03 — 観戦予定解除後にタブ表示だけ変化する現象（A02・条件付き調査）
Local04記録: 予定一覧で削除済み、タブ操作時に遷移元の予定詳細が残る現象1回。再起動後正常。データ破損の証拠なし。実機1台 Android15/API35、user0、追加profileあり。以前の画面画像は残っていない。現行コード: AppShell.xamlは5つのShellContent TabBar、AppShell.xaml.csはAttendancePlanPage等のglobal route登録、HomePage.csはGoToAsync(AttendancePlanPage)とNavigation.PushAsync(MatchDetailPage)、AttendancePlanPage.OpenMatchDetailsAsyncはPushAsync、RemovePlanAsyncはDelete→LoadAsync、MatchDetailPage.ToggleAttendancePlanAsyncは条件付き解除→alert→状態更新、詳細画面に留まる。PageStyles.WithBottomNavigationは単一Shell TabBarへの互換wrapper。これらは関係経路であり、根因未確定。
- 変更前の既存検証済みAPKと合成予定を使って、ホーム→予定一覧→詳細→解除/戻る→各タブ→ホーム、予定一覧から解除→各タブ、詳細画面から解除、キャンセル、連続タブ/Back、画面離脱復帰を安全な範囲で再現。公式日程の合成予定のみ。既存予定を操作しない。Shell.CurrentState.Location/CurrentItem/CurrentPage、各sectionのnavigation stack、Navigating/Navigated、OnAppearing/Disappearing、操作時刻とasync完了順を個人情報を含まない形で記録。ログ取得に必要な診断は最小限、権限回避や外部転送は禁止。現在APKでの観測が不可能ならその制約を記録。
- Shellのタブごとのstack保持、global routesとPushAsync混用、解除後の表示状態、OnAppearingの非同期更新、二重navigationの競合を切り分ける。単にstackが保持される正常挙動と、選択タブと表示内容の不一致/解除済み予定のstale表示を区別。ユーザーの選択と表示が一致すること、保存済み予定の明示操作から戻った一覧/ホームが最新状態になることを期待結果とする。
- 根因が確認できた範囲だけ、Shellの正規navigation、適切なawait/排他、解除成功時の画面更新/戻り先などで限定修正。全タブstackを無条件破棄しない。既存Back操作や保存済み予定以外の試合詳細、ランキング/選手/フィルタ画面を壊さない。既存C18の条件付き削除・fixture一致・更新時刻比較・seat/note保全を弱めない。Navigation.RouteForと実画面経路のテスト可能部分を回帰。再現できない場合は憶測だけでnavigation全面変更を行わず、調査結果と未再現を記録。
- 合成予定の通常再起動前後保持、許可範囲のcache操作後保持も同時確認できる場合は実施する。ただし既存の日程cache消去は別許可が必要。日常端末でのDB直接編集/実データ抽出/障害注入なし。合成予定だけ終了時に解除し、既存予定/お気に入りの状態を保持する。

## 4. U04 — 選手データ更新失敗（A06・配信状況とコードを分離）
実機は1,446人の一覧を表示したまま「選手データ更新失敗」。原因を断定しない。ChatGPTが固定時点のGitHub上の配信先を確認した結果、repoはpublic、v2の配信先 raw.githubusercontent.com/tksapec/OneRugbyNavi2/player-data/player-data/manifest.json に対応するbranch player-dataは存在せず、GitHub Contents APIは refなしの404を返した。mainにはResources/Raw/player-catalog-manifest.json（formatVersion1）とcatalogが存在する。mainのcatalog blobは7c6c49386245f44550c17b0e2acfbc8d6dfe45c5、4,132,735 bytes。現行同梱版とは別の内容である可能性がある。候補revision11は読取専用branchであり未配信。最新状態は作業開始時に再確認。v2未配信自体はコード障害と断定しない。
- PlayersPage.UpdateCatalogAsync、PlayerCatalogDistributionService.UpdateAsync（v2 404→PlayerCatalogDistributionUnavailableException）、WasV2Installed/LoadCachedCatalogAsync、PlayerCatalogUpdateService（v1 main fallback、古い/不完全catalog拒否）、PlayerCatalogLoader/Cacheを確認。実端末の更新時刻、表示されたエラー分類、可能ならHTTP status/final URI/例外型・原因（token/個人データなし）を取得。公式のraw endpointへ必要最小限のGETでstatus/byteLength/hash/manifest/検証結果を照合。mainのv1と同梱v1の比較順・ロスターcoverage・更新日/内容の差、cached v2の有無/markerによりfallbackが許可されるかを安全な隔離fixtureで再現。日常端末のapp private data抽出・書換え・marker削除は禁止。
- v2未配信でv2未導入かつ正当なv1 fallbackが可能なら既存契約どおり保持/更新。配信されていない/古いremoteを正常に検証拒否しただけの場合、ユーザー向け表示が「更新できる新データがまだ公開されていません」「現在のデータを表示しています」等の正確な区別になるよう、現行契約を守った必要最小限の表示/エラー分類改善を検討。実通信障害、データ不正、rollback拒否、未配信、確認済みを混同しない。実際の通信失敗を成功扱いしない。未導入v2の404と導入済みv2のrollback/消失は区別する。v1/v2既存キャッシュ保全、C19/C20、hash/size/URI/カテゴリ/出典/rollback/timeout/old generation復旧を維持。広範囲catchや例外握り潰し禁止。
- 根拠に基づく該当テスト（v2 404/v1 current/older/invalid、v2導入済み、offline/recovery、更新ボタン・離脱復帰・二重起動）を追加/更新。既存manifest/選手データ/配信URL/main/player-data branchを変更しない。候補を直接参照するよう切替えない。v2正式配信が必要な場合は別工程の条件として報告するだけ。実端末で更新成功を確認できない場合は原因・未確認を明確にする。

## 5. 統合検証・APK
Local03の専用.NET11.0.100/workload11.0.100.1/MAUI11.0.0/package11.0.10/JDK17/API37/build-tools37.0.0/platform-toolsを再利用。すべてのdotnet起動前にprocess限定 DOTNET_GENERATE_ASPNET_CERTIFICATE=false。証明書store事前事後比較（秘密鍵取得なし）。既存SDK/IDE/環境変数/証明書/keystoreを上書き/削除/再作成しない。Local02の証明書1件の事前状態不確実性を解消済みとしない。
独立review後の最終製品/testで C#全suite（基準464/0/0、候補revision11統合test、追加数）、Python29基準、両v2 validator、既知v1出典不足2件（新規エラー有無）、analyzer、4project direct/transitive脆弱性scan。既存Windows SQLite cleanupと.gitattributesを維持。候補は固定SHA/raw byteを検証し、製品にコピーしない。全coverageや性能ベンチマークの再実施不要。新規UI/表示テストは意味あるassertを追加する。過去の成功を今回実行と混同しない。
隔離clean worktree、固定SDK、Debug clean buildとsingle-node Release publish（-m:1 -nodeReuse:false -p:UseSharedCompilation=false、AndroidSdkDirectory/JavaSdkDirectory明示、失敗時diag）。旧APK/bin/objを流用しない。新APK実在path/size/hash/versioned copy/ID1.0.0/10000/min24/target37/ABI/permission/backup除外/Debug signer/NOTICE26,425 bytes/hash146eda24abf115f7839547c6f23737cb8e4e5421c2593e42bd713ee29bf8467c/app・Core・Infra afterlink→両ABI assembly-store→APKを確認。基準Local03 APK 31,920,420 bytes、SHA-256 E7169FBB516FB9FDBEA14EE1F4CB8E50F0CB5E285D6377E77539A786D0B4018D、signer SHA-256 9a1d8803e3cbb684d32692f2a246a9f8d63f17350855c405e63f56c736bfe8bc。正式署名/配布/version変更禁止。

## 6. 実機回帰・安全ゲート
今回の新APKはLocal04のAPKとは別artifact。Local04の上書き許可は新APKへの無条件の許可とみなさない。ユーザーが今回の開始指示で「Local04と同じ指定端末のuser0に限り、検証済み新APKへの上書きと合成データ操作を許可」と明示した場合に限り、新APKのhash/package/ABI/SDK/署名/version互換・対象確認後に通常のadb install -r --user 0を実施可能。追加profileにもpackageが存在したことを考慮し、Androidではpackage codeがユーザー間で共有される場合があり、--user 0だけでは他profileの実行コード不変を保証しない。対象全profileへのコード更新影響を確認し、ユーザーがそれを明示的に許可していない場合は更新保留。別profileへのアプリ操作、データアクセス、設定変更は行わない。以前の同署名/同versionの成功だけで安全を仮定しない。署名差・対象不明・保全不明・hash不一致はinstall停止。uninstall/pm clear/DB直接操作/データ抽出/障害注入/強制端末設定変更/実データ操作は禁止。
変更前現APKのbaseline観測と通常合成データ操作は今回明示許可の範囲で行う。変更後は同端末/同条件でU01〜U04を一括回帰。A01〜A15のうち通常操作で可能な未確認を追加確認（合成観戦予定を保持した通常再起動、画面遷移、検索、更新、通信復帰、light/dark、文字倍率/TalkBack等）。端末設定変更はユーザー本人が操作する。日程cache削除は実キャッシュにも影響するため別許可、A11完全移行/backup/restore、A15 WAL/active reader/電源断・故障注入は専用隔離環境と別承認。公式サイトの過大通信、外部共有/カレンダー確定/購入なし。実機/許可がなければ新APK生成・静的確認まで進め、手動確認手順を一つにまとめる。再buildを挟む度に無断上書きしない。実機合格は実測したcaseだけ。

## 7. 成果物・Git・終了
docs/phase0/local-05.md、local-05-acceptance.md、必要に応じ ui-color-guidelines.md（role、light/dark pair、contrast、適用箇所と例外）およびAPK記録、current-specification.md等の関連箇所を更新。U01〜U04ごとの根拠、実施/未実施、修正/保留理由、RED/GREEN/独立review、画面の確認条件・証跡、全検証、APK、残件を記録。A01〜A15は前回からの増分と累積、部分合格/不合格/未確認を区別。正式選手データ反映・v2配信・v1既知エラー・正式署名/配布権・全受入/main統合を未完了のまま保持。
ユーザーが本指示を渡した場合、固定開始SHAを祖先とするcodex-work/local-05への通常commit/pushのみ許可。main、Cloud、Local01〜04、codex-instructions、選手候補/配信branch変更、force push/merge/PR/release/GitHub Actions起動/外部送信禁止。workflowでpush起動がある場合は保留。秘密/PII/端末serial/実データ/鍵/APK/画像/SDK/候補/巨大ログはcommitしない。diff check、staged check、最終検証対象SHAと最終commitの対応、保護branch/データblob不変、remote SHA一致、clean確認。
日本語で結果を報告し停止。実機未確認事項、配信未公開に起因する問題、次に必要な許可をまとめる。追加Batch、main統合、正式配布、選手データ公開を独断で開始しない。

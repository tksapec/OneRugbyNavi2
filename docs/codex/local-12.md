# Local 12 — その他メニューのタブ復帰・選手配信確認
2026-12-05
開始: codex-work/local-11 / 267308e1ff15d403c44275dc80320b0e426a3161
作業・保存: codex-work/local-12
main: ef71554180084bbbecc5575c14581e7a434b8f1c
正式配信: player-data / e8af3cf1eff1c8ce66538f4b62bcbbac655eed56
候補原本: player-data-review/2026-12-02 / 55949e0b6ac47d35fecfc2286908eed0f1d4d57c

## 0. 目的・制約
ユーザー訂正を優先する。日程→詳細→観戦予定追加→その他→観戦予定で追加済みを確認している。保存が再起動まで反映されないという最初の報告は撤回された。実際の問題U07は「その他→観戦予定→別tab→その他tabで観戦予定一覧が残り、その他メニューを選べない」。保存処理/DB/状態controllerの全面変更は不要。U06保持詳細の解除ラベルはLocal11手動未確認のまま、追加・解除・取消、両ロゴ、タブ/Back、seat/note、お気に入り維持の5項目はユーザー報告で合格。今回U07の原因を調べて最小修正し、直接関連する回帰を行う。ユーザーの公開依頼に基づきChatGPTがplayer-data branchを作成済み。選手更新はコード変更せず公開データを用いた動作確認のみ。
原則GPT-6 Luna・推論強度「低」(Low/軽)。Superpowersのsystematic-debugging、writing-plans、TDD、executing-plans、独立review、verification-before-completionを適用。実効設定と実施結果を記録。原因調査・修正・独立review・最終検証・APK・実機またはユーザー手動確認を一括で進める。既往の場当たり的なShell補正を反復せず、観測と設計根拠を確認。既存の製品機能/操作性/データ保全を維持。3回以上の根因対策失敗なら同設計の反復を止めて報告。
開始時AGENTS.md（存在時）、git status/HEAD/remotes/workflow、未commit/未追跡を確認し隔離worktree。既存変更破棄、force操作禁止。参照 docs/phase0/local-07.md、local-10.md、local-11.md、local-11-acceptance.md、current-specification.md。許可範囲はその他タブへの復帰/子画面の戻る導線、関連テスト/資料。観戦予定DB/schema/key/保存処理、U06 controller、選手データ/manifest/URL、ロゴ資産、依存、SDK、permission、version、署名を変更しない。U06を壊さない。main、正式配信branch、候補branch、既往branch、指示書branchを変更しない。

## 1. U07 原因調査と修正
ソース確認: AppShell.xamlの5 ShellContent、Shell.NavBarIsVisible=False。MorePage.csは観戦予定/ランキング/アプリ情報を相対GoToAsync global routeで開く。AttendancePlanPage.cs、RankingPage.cs、InfoPage.csの見出しに明示的な戻る導線がない。AppShell.xaml.cs OnNavigating は遷移元がMatchDetailPage/AttendancePlanPage、sourceがShellのitem/section/content changed、targetが完全一致rootの場合のみcancel後Task.Yield→絶対route。遷移元が日程等のrootで遷移先Moreの保持stackが存在する場合をカバーしていない可能性。BottomNavigationRoute.GetTabRootAfterPushedPageと既存testは遷移元名・完全一致target中心で、遷移先自身のstack保持を扱わない。MAUI Shellの通常のtab別stack保持と不正なnative tab/本文の不一致を区別。具体的根因は実行時確認前に断定しない。
- RED: 同じAPKでMore→観戦予定→日程/ホーム/チーム/選手→More、More内からランキング/情報→別tab→More、同一More再選択、Android Backで再現を確認。画面が取得できなければユーザー報告をREDの実機観察として区別、必要最小限の匿名traceと既存版MAUI Shellのroute/stack契約を照合。Shellの現在page/section/target/source/stack、選択tabと本文を対応付ける。UIAutomator failureが続く場合は再調査を長引かせず、画面が読めないまま座標操作しない。
- 受入仕様: 「その他」tabを明示選択した場合はMorePageのメニューを表示。観戦予定/ランキング/アプリ情報から別tabを選び、Moreへ戻ってもメニューを開ける。その他タブの子画面には目に見える戻る導線を用意し、元画面へ戻れる（Home起点の観戦予定は元のHome側へ戻る）。同tab再選択がnative eventとして取得できない場合も子画面の戻る操作で確実にメニューへ戻れる。明示的な子画面の遷移を誤ってrootへ戻さない。Scheduleなど他tabの履歴/既存Backを無条件に消さない。
- GREEN: 公式MAUI11 Shellの実装/イベント契約に基づき、遷移元の型名だけに依存せず、More選択の意図と遷移先section/stackを判別する限定設計。既存のTask.Yield再入対策やU06 Shell.Navigated refreshと競合しないこと。イベントcancel/deferral/再入/例外・連続タップ、画面生成時のnull/初期化、明示GoToAsyncとの区別を確認。固定delay、無限retry、全tab一律pop、画面を隠すだけ、広範なrouter再設計は不可。必要ならMore子画面の共通headerに明示Backを追加（既存色/48dp操作領域・読み上げlabel維持）。既存global route/通常Backと整合。修正前に再現条件に対応するtestを追加。Core helperで実測route/section/操作意図の境界を検証し、実機Shell動作をhelper testだけで保証しない。
- 回帰: More→観戦予定→各tab→Moreメニュー、ランキング/アプリ情報も同様、同tab、Back、Homeから予定/詳細、Schedule詳細、選手modal、U06旧解除label、合成予定の追加/解除/取消・保存、ロゴ、既存お気に入り。Home/Scheduleの正常なstack保持やU03修正を壊さない。必要な経路を最終APKで3回程度。中間APKと最終APKの証拠を区別。UIAが使えない場合は本人の目視手順を一括提示して未確認と記録。実機成功を作らない。

## 2. 選手データ更新（読取・通常UIのみ）
ChatGPTがユーザーの明示依頼に基づき player-data branchを新規作成。commit e8af3cf1eff1c8ce66538f4b62bcbbac655eed56、tree ba955d1335c08907cd4d43738c1c71706c790bc5。manifest/参照27shard/2 schema/.gitattributesの31blobのみ、candidate原本のmanifest/shard blobと一致、全27size一致、revision11/1451人/27チーム/2026-27、参照shard合計3289186 bytes。旧/誤名の非参照ファイルは現配信treeに含めない。manifest SHA-256既往 3921d57e6bf2936278e983bd9a976c7e7253b4de8d249809b11a39b1d1f2ec87。配信先 https://raw.githubusercontent.com/tksapec/OneRugbyNavi2/player-data/player-data/manifest.json の読戻し確認済み。個別事実/権利は未確認、未確認category70は推測補完しない。正式アプリ一般配布の承認ではない。
- 通常の選手データ更新でrevision11が取得可能なことを、ユーザーが許可する通常UI操作で確認。1回の更新、1451人表示、全27team、更新結果、検索/絞込、既存の表示保持。既にユーザー更新済みなら実績を区別。v2導入後の更新失敗はHTTP status/配信manifest、cache世代、更新判定を安全な範囲で切り分け、正式配信branchの書き換え/削除、revision rollback、validator緩和、v1強制上書き、URL変更、cache/DB直接操作は禁止。新たなデータ障害は報告し別承認。端末画面を取得できなければ本人操作に切替。成功していない更新をPASSとしない。
- 選手データの公開は完了済みのため再公開や新規データcommitを行わない。将来の更新は別工程、revision単調増加とimmutable shard維持。

## 3. 最終検証・端末安全
既存専用.NET11.0.100/workload11.0.100.1/MAUI11.0.0/package11.0.10/JDK17/API37/build-tools37.0.0/platform-toolsを使用。全dotnet起動前process限定DOTNET_GENERATE_ASPNET_CERTIFICATE=false。証明書/keystore事前事後read-only照合、永続環境変更・生成/削除/trustなし。対象TDD/独立review/修正後、最終C#全suite（528/0/0基準、固定revision11候補integrationをONERUGBY_PLAYER_DATA_CANDIDATE_MANIFESTで実行）、Python29、analyzer、4project脆弱性検査。既往byte照合を同一blobで参照。全coverage/性能/全面監査不要。変更成立時のみclean Debug/Release single-node publish（-m:1 -nodeReuse:false -p:UseSharedCompilation=false、SDK/JDK明示）。APK実在path/hash/size/versioned copy/package com.tksapec.onerugbynavi2/1.0.0/10000/min24 target/compile37/arm64-v8a,x86_64/permission/backup除外/署名/LICENSES 26425bytes/hash146eda24abf115f7839547c6f23737cb8e4e5421c2593e42bd713ee29bf8467c/両ABIのlinked assembly→store→APK由来を確認。既往Local10 APK 31944996 bytes/hash 2BA0CD7D6245817DD2DBF725AC8FC679F52597ED4C843E34C5A5B0CFAB9AAD35、debug signer 9a1d8803e3cbb684d32692f2a246a9f8d63f17350855c405e63f56c736bfe8bc。
今回の明示許可がある場合のみ、同指定端末user0の診断/最終APKをhash/署名/ID/version/API/ABI照合の上で上書き。共有package codeの他profileへの影響を含む許可が必要。別profile操作、実データ編集/抽出、uninstall、pm clear、force-stop、DB/cache直接操作、設定変更、lock回避、故障注入禁止。合成予定1件だけ、終了時に自分の予定のみ解除。既存お気に入り・予定を維持。画面取得不能ならユーザー目視。公開Git記録に端末serial/profile/host名/実fixture・座席/メモ/画面/XML/秘密を残さない。既存Temp削除policy回避なし。

## 4. 記録・完了
docs/phase0/local-12.md、local-12-acceptance.mdに根因、RED/GREEN、独立review、検証、APK、ユーザー報告/実機/自動testの区別、U07・選手更新・U06残件、正式データ公開の固定SHAを記録。正式署名、個別事実/権利、main統合、隔離受入項目は別工程。コード変更なしなら再build不要。ユーザーの指示で固定base子孫のcodex-work/local-12へ通常commit/push。main/Cloud/Local01〜11/候補/正式配信/指示書branch不変、force/merge/PR/release/Actions起動禁止。workflowがpushで起動なら保留。git diff --check、staged差分、個人情報/製品data不変、remote SHA一致、clean確認。日本語で結果を報告し停止。
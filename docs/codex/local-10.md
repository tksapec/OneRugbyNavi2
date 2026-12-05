# Local 10 — 観戦予定状態の同期・最終アプリ受入・公開資料の情報保護
2026-12-05
開始: codex-work/local-09 / 888c9338103632837134ac0da9d5ec47685ad743
作業・保存: codex-work/local-10
main（読取専用）: ef71554180084bbbecc5575c14581e7a434b8f1c
候補選手データ（読取専用）: player-data-review/2026-12-02 / 55949e0b6ac47d35fecfc2286908eed0f1d4d57c

## 0. 目的・制約
ChatGPTはLocal09の8ファイル差分、mapper/resolver実装と6追加test、記録を確認し、ロゴ修正を実測範囲で承認。C#519/0/0、Python29、Debug/Release、独立reviewの中以上0は既往実績。Local09最終APKで残った古い観戦予定解除ラベル（U06）を原因から修正し、直接関連するresolver分岐試験（U05 Low）を必要最小限で補完、公開記録の個人情報を匿名化、最終検証・実機回帰・リリース判断資料を一括実施する。重大な回帰以外は追加の全面監査や細部改善を繰り返さない。正式選手データ調査・公開、正式署名、main統合は別工程。本Batchで通常実機受入を終えることを目指すが、未実施を合格に変更しない。
原則GPT-6 Luna、推論強度「低」（Low/軽）。明示指定なしに変更しない。Superpowersのusing-superpowers、systematic-debugging、receiving-code-review、writing-plans、test-driven-development、executing-plans、requesting-code-review、verification-before-completionを実使用。モデル/skill/reviewer確認可否を記録。根拠がない変更はしない。独立レビュー指摘は同工程で対応。必要な判断だけ保留し安全な独立作業を継続。
AGENTS.md（存在時）、status/branch/HEAD/remotes、未commit/未追跡/worktree/workflowを確認。固定開始SHAの隔離worktree、指示書branch参照専用。reset --hard/git clean/force checkout/force push禁止。参照 docs/phase0/local-09.md、local-09-acceptance.md、release-readiness-local-09.md、local-07.md、local-08-acceptance.md、local-01-acceptance.md、current-specification.md、ui-color-guidelines.md。
許可変更はU06の画面状態同期と直接関連するtest、U05分岐test補完に必要な最小seam、匿名化対象資料及び今回記録のみ。選手データ/manifest/shard/画像資産/配信URL/DB schema/plan key/依存/SDK/permission/version/署名を変更しない。既存のC18 fixture照合・更新時刻保護を弱めない。正式公開/main/PR/release/署名は別承認。

## 1. U06 — 保持された試合詳細の観戦予定状態同期
Local09記録: Moreで合成予定を解除した直後、Schedule側の保持detailを表示すると旧「観戦予定から解除」が一時表示。Back後同fixtureを開き直すと「追加」。古いボタンは操作されていない。既存の条件付きdelete guardは他予定・古いsnapshotからの削除を防ぐ設計だが、実際の旧ボタン操作の安全性まで端末確認したわけではない。
コード確認済み: MatchDetailPage.cs L80〜125 OnAppearingはLoadAttendancePlansAsyncをawaitした後に状態を設定しUpdateAttendanceButton。開始時に以前のready/allowed/snapshotを無効化せず、複数OnAppearingの完了順を制御する仕組みも見当たらない。L127〜139はready/allowedで文言/有効状態、L613〜660 ToggleAttendancePlanAsyncは状態をgateにして条件付きdelete、SaveAttendancePlanAsync、finallyでbutton再有効化。AppShell.xaml.csのLocal07対策はCancel後Task.Yield→GoToAsync。今回の原因は未確定（OnAppearing未発火、再活性化時の読込待ち、古い非同期結果の上書き、mutationとrefresh競合等）。
A. RED: Local09 APKでSchedule→detail（登録済み）→More→予定一覧→解除→Schedule保持detail、逆方向の別画面から登録/再表示、Home起点、同tab再選択/Back/連続切替で実測。個人情報なしの必要最小限のtraceでOnAppearing/OnDisappearing、Shell.Navigated、現在page/section、DB読込開始完了、generation、ready/allowed、mutation開始終了、button表示の時系列を対応付ける。旧ラベルがいつ/何秒残るか、OnAppearing発火有無、DB read結果を切り分け。診断buildが必要なら機能変更前に限定実施。旧APKでの再現不能なら記録し、確認できるコード上の非同期安全性だけを最小改善。架空traceや固定delay禁止。
B. GREEN: 現在表示中の試合に対する最新予定状態が確認できるまで「確認中」等で操作無効。旧read結果は世代/表示状態で無効化し、最新readとmutationを一貫した状態管理にする。異なるfixtureのsnapshotを共有しない。refresh/書込中の重複操作防止、成功/失敗/取消後の最新状態確認、例外観測、表示時の復帰。必要ならShell再活性化の実際の通知経路を利用する。二重購読/ページ保持によるleakを防止し、不要な全ページ更新/全stack破棄/ポーリングなし。保存済み予定自身の明示操作と通常fixture詳細を区別し、削除済みsaved plan詳細を勝手に新規登録可能にしない。C18のSameFixture、updatedAtによる条件付きdelete、曖昧候補/読込失敗時の安全側停止、座席/メモ/attended/ticketの保全を維持。mutationのconfirmation中に外部状態が変化した場合も古い状態からの誤操作を防ぐ。DB失敗後に成功と表示しない。既存U03を壊さず、必要がなければAppShellの遷移処理は変更しない。
C. テスト: 実測原因に対応する決定的な状態制御テスト（遅延read、reverse completion、離脱復帰、外部追加/解除、read失敗→retry、mutation中のrefresh/二重操作、stale snapshot、同code別対戦、明示saved plan解除）。Core/Infrastructureで必要最小限のstate/依存seamを使用し、MAUI frameworkをCore-only testへ無理に導入しない。既存Repository安全性試験とUI実機の証拠を区別。実際の表示更新が必要なcaseはhelper testだけで合格としない。
D. 最終APKで再現経路を3回程度回帰、逆方向の登録更新、More/Home/Schedule/Back、確認cancel、保存済み予定の削除・通常detailへの再表示、合成seat/note/attended/ticket保全、既存お気に入り保全。読込中に古い操作ラベルが有効にならず、最終状態がDB/UIで意味的に一致すること。実DBへの直接アクセスはしない。実機制約があれば該当未確認のまま。中間APKの成功を最終APKへ転用しない。

## 2. U05 Low — resolver転送のテスト補完
AttendancePlanStore.cs L24〜26 ToMatchはAttendancePlanMatchMapper.ToMatchへTeamLogoResolverを渡す。CreateMatchDetailPageAsync L41以降はfallback mapperとcache-hit ScheduleViewModel.ToMatchにresolverを渡す。Local09 testsはmapper/generic converterを固定するが実際のcache-hit/fallback分岐のresolver転送を直接固定していない。既存6 testsと実機D2の肯定的証拠を維持。U06と直接関連する最小seamが自然に得られる場合のみ、cache hit/欠落/曖昧/読込異常の選択結果・resolver・season/name・stored plan keyをテスト。不要なMAUI依存追加や大規模service再構成はしない。分岐testのためだけに製品を再設計しない。安全な補完が難しければLow残存、理由と既往証拠を記録。最終APKのHome予定カード、Home/More予定一覧詳細、Schedule同fixture、両ロゴ確認。全27 team resolver test維持、実機Teamsの表示範囲を明記。全27件目視を行う場合は通常スクロールのみ、画像保存不要。未知team/過去season/同梱fallback契約維持。

## 3. 公開資料の情報保護（優先）
GitHub APIでrepo visibility=publicを確認。docs/phase0/local-09-acceptance.md の対象端末欄にはADB固有serialとuser表示名が記載され、従来の個人情報をcommitしない制約に反する。現在treeの該当箇所を匿名化し、端末機種/Android/API/ABI/画面条件/user0のみの操作という検証に必要な情報を残す。実値を指示書、新規記録、commit message、最終報告へ再掲しない。今回追加資料と関連受入記録に端末ID、アカウント名、PCローカルユーザー名、実予定/座席/メモ、個人情報入りUI XML/画像、秘密等がないか限定的に確認。作業者パスは必要に応じ%LOCALAPPDATA%等の匿名変数を用い、実際のローカル参照先はユーザー向け報告で必要範囲のみ示す。公開repoの選手情報は本来の製品データであり、この匿名化指示による無断削除・変更対象外。APK hash/signer fingerprintは検証根拠として維持、private key/keystore本体は取得しない。
通常commitで現在treeを匿名化しても過去の公開commit/branchには残る。過去履歴の削除完了と称さない。Local09及び過去branch、main、公開設定、履歴は変更しない。force push、branch削除、history rewrite、repo private化、外部連絡は禁止。公開履歴に残る範囲と別承認での対処案を値を繰り返さず報告。公開review候補branchは正式配信branchでなくても公開repo上のデータとして閲覧可能であることをリリース記録に反映する。
Local09の画面/XML/pull APK/監査用Tempの削除はpolicy拒否。回避や広範囲削除禁止。所有ファイル・内容・保存場所をローカルで確認し、個人情報含有の可能性を区別。今後必要最小限の一時取得、匿名化、Git外保持。ユーザーによる手動削除の対象を必要ならローカルパスで提示するだけ。既存ファイルは無断削除しない。

## 4. 選手データ・リリース準備（資料のみ）
Local09の4-way matrix 8/2/8/2は同入力で両validator同診断、6選手7 source claim追加が原因と説明済み。再実行や全員調査の反復不要。残る同梱v1のHunter Paisami/Grant Williamsの2 source claim、候補revision11の未確認70/1451（公式カテゴリ1381、95.18%）、全27チーム、候補機械validator成功と個別事実/権利の違い、候補公開repo上の状態、正式player-data配信branch不在を明記。未確認カテゴリは現行UIで未確認扱い、過去カテゴリ繰越なし。70件を一律障害としないが内容・権利を未確認のまま正式公開承認しない。候補・同梱データ/manifest/URLを変更しない。配信・署名・main統合の具体作業は別承認。個人利用の検証APK、正式データ配信、一般公開配布を区別し、各用途で必要な判断（data/logo権利、正式署名、既存debug installとの互換性、version/配信、旧版移行、残存受入）をまとめる。用途が未指定なら公開配布を前提に勝手に進めない。公開branch、正式鍵、PRを作らない。追加データの事実確認はChatGPT側の別作業。既に完了したmatrixを再度課題にしない。

## 5. 検証・実機・環境保全
Local09専用環境 .NET11.0.100/workload11.0.100.1/MAUI11.0.0/package11.0.10/JDK17/API37/build-tools37.0.0/platform-tools再利用。全dotnet起動前process限定DOTNET_GENERATE_ASPNET_CERTIFICATE=false。証明書store/既存debug keystore事前事後read-only照合、生成/削除/trust/正式鍵探索/永続環境変更なし。Local02証明書不確実性は履歴保持。
製品/test変更時は対象RED/GREEN、独立reviewと指摘修正後の最終C#全suite（519成功/0skip基準、revision11候補統合testをONERUGBY_PLAYER_DATA_CANDIDATE_MANIFESTで実行）、Python29、analyzer、4 project NuGet脆弱性検査。候補固定SHAの既往全27shard raw照合を再利用できる場合は同一性確認、CRLF変換禁止。必要最小限再実行。coverage/全性能ハーネス不要。隔離clean Debug/Release single-node publish（-m:1 -nodeReuse:false -p:UseSharedCompilation=false、SDK/JDK明示）。最終APK実在path/hash/size/versioned copy、ID com.tksapec.onerugbynavi2、1.0.0/10000、min24 target/compile37 arm64-v8a/x86_64、権限/backup除外、debug signer、LICENSES 26425 bytes/SHA-256 146eda24abf115f7839547c6f23737cb8e4e5421c2593e42bd713ee29bf8467c、変更assembly→linked assembly→両ABI assembly-store→APKの由来を確認。Local09比較APK 31940900 bytes/hash 12F5CF25A4347FD1FA6E0058B0B3A49BFC1BB3E361BA60D0D63BFEBF67345643、signer 9a1d8803e3cbb684d32692f2a246a9f8d63f17350855c405e63f56c736bfe8bc。コード変更なしならAPK再build不要。
同指定端末user0の診断用・最終APK上書き、共有package code更新が他profileにも及ぶ可能性、合成予定通常UI操作を今回ユーザーが明示許可した場合のみ。個別hash/署名/ID/version/API/ABI/対象確認後のadb install -r --user 0。署名不一致・対象不明・保全不明は停止。他profile操作、実データ編集/抽出、DB/cache直接操作、pm clear/uninstall、force-stop、故障注入、端末設定変更、lock回避、外部送信禁止。既存予定と衝突しない合成1件だけ使用、終了時に自分の予定だけ解除。ユーザーによるunlock/USB承認が必要。font scale/TalkBack/機内modeの変更不能は既往制約として受け入れ、再要求やADB変更を行わない。A01〜A15の既往/今回/未確認を累積し、U06/U05/関連U03を中心に回帰。既存自動testの証拠を明示し、通常端末で隔離fault/migration/WAL/API24を無理に再現しない。重大な不具合を発見した場合は再現・影響と最小案を記録。今回修正の範囲を超える場合は別承認。

## 6. 成果物・Git・完了
docs/phase0/local-10.md、local-10-acceptance.md、release-readiness-local-10.mdを作成し、必要な現tree匿名化と関連仕様の最小更新。検証記録、RED/GREEN、独立review、最終APK実機、U06/U05判定、残存リスク、データ/公開/署名/統合の判断事項をまとめる。過去記録の匿名化以外は履歴保持。未確認の全A01〜A15をPASSとしない。重大なコード問題が残らなければ通常アプリ改修を終了し、次はデータ・リリース判断へ進めるよう提案する。無限に小改善Batchを追加しない。
ユーザーが本指示を渡した場合、固定開始SHAの子孫としてcodex-work/local-10への通常commit/pushのみ許可。同名branchがあれば履歴保護。main/Cloud/Local01〜09/codex-instructions/候補/配信branch不変。force push/merge/PR/release/GitHub Actions起動/外部送信/設定変更禁止。workflowでpush起動なら保留。秘密/PII/端末serial/実データ/鍵/APK/SDK/候補/画像/巨大ログをcommitしない。diff check、staged check、個人識別情報チェック、保護branch/data/assets blob不変、最終検証対象と最終commit対応、remote SHA一致、clean確認。
日本語で結果、U06根因と最終APK実機、U05補完の採否、全検証、匿名化と過去履歴残存、未確認、用途別リリース判断、Superpowers/モデル、commit/remote SHAを報告して停止。追加Batch、データ公開、正式署名、main統合を独断開始しない。

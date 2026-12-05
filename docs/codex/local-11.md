# Local 11 — インストール済み最終APKの限定受入・アプリ本体工程の終了判定
2026-12-05
開始: codex-work/local-10 / 393c475d14c9da3a5f269766d7f77be3f2d57b8b
作業・保存: codex-work/local-11
main: ef71554180084bbbecc5575c14581e7a434b8f1c
候補選手データ（読取専用）: player-data-review/2026-12-02 / 55949e0b6ac47d35fecfc2286908eed0f1d4d57c

> **For agentic workers:** Superpowersのexecuting-plans、verification-before-completion、必要に応じsystematic-debuggingを適用する。実施項目は一括で進める。

## 0. 目的と制約
ChatGPTはLocal10の19ファイル差分、AppShell.xaml.cs、MatchDetailPage.cs、AttendancePlanActionStateController.cs、9追加test、検証資料を確認。状態同期の修正と自動検証記録を承認。実機目視だけは未確認。今回はLocal10最終APKのU06/U05および直接関連するU03の限定確認、アプリ本体の通常受入終了判定に集中する。全suite、validator、ビルド、APK再生成/再install、全coverage、全画面再監査、SDK導入、データ調査の反復は不要。新規製品/test/config/data変更は禁止。U05分岐testのためだけに既存MAUI serviceを再構成しない。新規問題を実測した場合は再現/重要度/影響/修正案を記録し、修正は別承認。重大問題が無ければ通常アプリ改修を終え、データ・配信・用途別リリース判断に移る方針。未確認をPASSとしない。
原則GPT-6 Luna・推論強度「低」(Low/軽)。明示指定なしに変更しない。Superpowersのusing-superpowers、writing-plans、verification-before-completion、必要時systematic-debuggingを使用。実効設定確認可否を明記。資料のみなので独立コードレビュー不要。AGENTS.md（存在時）、status/HEAD/branch/remotes、未commit/未追跡、worktree/workflowを確認。既存変更を保護し隔離worktreeを使用。指示書branchは参照専用。reset --hard/git clean/force checkout/force push禁止。
参照 docs/phase0/local-10.md、local-10-acceptance.md、release-readiness-local-10.md、local-09-acceptance.md、local-07-acceptance.md、local-08-acceptance.md、local-01-acceptance.md、current-specification.md。既往C#528/0/0（revision11統合を含む）、Python29、analyzer exit0/workspace warning1、4project脆弱性0、Debug/Release成功は今回の再実行ではない。Local10のU05 Low分岐test不足と過去公開履歴に残る識別情報は残件維持。

## 1. APKと実機ゲート
- Local10 worktree内 bin/Release/net11.0-android/OneRugbyNavi2-v1.0.0.apk を読取使用。実在path確認。
- 31,944,996 bytes / SHA-256 2BA0CD7D6245817DD2DBF725AC8FC679F52597ED4C843E34C5A5B0CFAB9AAD35
- com.tksapec.onerugbynavi2 / 1.0.0 / versionCode10000 / min24 target/compile37 / arm64-v8a,x86_64 / debug signer 9a1d8803e3cbb684d32692f2a246a9f8d63f17350855c405e63f56c736bfe8bc。
- Local10ではinstall済みbase APKとhash一致、launchまで確認。今回も指定端末user0のinstalled package/hashを既存専用SDKのADBで非侵襲的に確認。既存のmemory stream hash方式を優先し、一時APKを増やさない。アプリprivate dataは抽出しない。不一致/未接続/ロックなら再install・lock回避しない。
ユーザーが今回明示許可した同じ指定端末user0の通常UI、合成予定の操作のみ許可。既存アプリ・他profile・既存実データ・お気に入り設定を変更しない。install/upgrade/uninstall/pm clear/force-stop/DB/cache直接操作/端末設定変更/障害注入/外部送信/カレンダー確定は禁止。日程cache削除も行わない。端末ロック解除/USB承認はユーザー本人。証明書/keystore/SDK/永続環境変更なし。dotnet起動は原則不要。必要な場合は起動前process限定DOTNET_GENERATE_ASPNET_CERTIFICATE=false。

## 2. UI確認手段の確保（最優先、短時間の切り分け）
Local10は診断工程後のUIAutomator native failureで画面階層取得が不能、最終UI回帰未実施。今回はまず通常の画面取得手段の利用可能性を確認。既存ADBでのforeground確認、必要ならUIAutomatorの最小1回の再試行（端末設定・既存データに影響しない範囲）、利用可能な既存画面ミラー/スクリーンショットのローカル表示手段を確認。既存環境に無断ツール導入しない。再現のためにアプリや端末の強制停止・再起動・設定変更・制約回避をしない。スクリーンショット/XML/個人データを外部転送・Git登録しない。可能なら保存を伴わない閲覧のみ。画面が読めない状態で座標操作や推測によるタップをしない。
画面取得が依然不能の場合、調査を長引かせず、ユーザー本人の端末での目視確認へ切り替える。以下§3の短いチェック手順を一度に提示。ユーザーの観察結果を受け取れない場合は、観察なしでPASSとせず手動確認待ちとして終了・報告する。ユーザーが既に操作結果を報告した場合はその根拠をユーザー報告と明記して採用。ユーザー目視結果とCodexが直接確認したものを区別。資料のみの準備を新しい実機受入成功と称さない。

## 3. 最終APKで必要な限定実機チェック
既に成功したLocal09以前の画面の網羅確認は不要。次の手順を一括で行う。既存予定がない試合を選び、試験用合成予定を1件のみ使用。ユーザー自身が手動操作する場合も同じ安全制約。
- U06主要再現: 日程→試合詳細→観戦予定を追加し「解除」を確認。詳細を保持したままMore→観戦予定一覧からその合成予定を解除。Scheduleへ切替、同じ保持詳細が表示される場合は「確認中」から「追加」へ変わり、古い解除ボタンが操作可能な状態で残らないことを確認。Schedule rootに戻る仕様の場合は再度詳細を開いて最新状態を確認し、保持detailそのものの試験ができたかを区別。前回観測と同じ経路を可能な範囲で3回。試験で追加した合成予定だけを解除する。
- 逆方向・取消: 別画面から同一合成予定を追加した後の詳細復帰で「解除」、解除確認の「戻る」では保持、実際の解除後は「追加」（明示的に削除済みstored plan詳細は操作不能が正しい）。読込中の無効化、同tab再選択、通常Back、Home/More/Schedule間のタブ選択と本文一致を確認。連打や遅延の確認は安全な通常操作のみ。実際の誤操作を意図的に発生させない。
- U05: 同一合成予定についてHomeの次の観戦予定カード→詳細、More予定一覧→詳細、Schedule→詳細の左右のロゴを確認。既存お気に入りの試合・ロゴが残っていること。全27チーム目視の反復不要。cache hit/fallbackの自動test不足は既往Low残件、通常端末でcacheを破損させない。
- データ保全: 合成座席・メモ、観戦済み、シーズンチケットの保存・再表示を確認し、自分の合成予定だけを解除、終了時の予定一覧と既存お気に入りを確認。実データ値を記録しない。従来のfixture/updatedAt保護を自動testの証拠と区別し、通常UI確認でDBの完全保全まで証明したとはしない。
- 追加の確認焦点: MatchDetailPage.ToggleAttendancePlanAsyncはgenerationを確認してからoperation gateを待つ。待ち中の再活性化・遷移や確認取消による競合は通常操作で観測可能な範囲のみ確認。古い書込/別画面への完了通知が観測されたら再現手順を記録。静的懸念だけで追加のコード変更や全面監査を始めない。
手動確認用の簡潔な操作順と「合格/不合格/確認できない」の記録欄を一つにまとめる。端末テーマ/フォント/TalkBack/機内モードの再変更要求は行わない。過去のlight/darkや他機種未確認は既往記録維持。以前の中間APKの確認を最終APKの証拠に代用しない。

## 4. 終了判定・情報保護
docs/phase0/local-11.md、local-11-acceptance.md（必要に応じrelease-readiness-local-11.md）に固定SHA、APK実測、確認手段、§3の実測/ユーザー報告/未実施、U06/U05/U03、A01〜A15累積の差分、重大な残件、用途別判断事項を整理する。アプリ通常受入が成立すれば、本体の通常改修を終了する提案とし、新しい細部改善Batchを起案しない。目視できない場合は手動確認待ち。既知の未実施項目を合格に繰り上げない。正式配信branch不在、v1残り2件、revision11未確認70件、個別事実/データ・ロゴ権利、正式署名、version/main統合、API24/TalkBack/隔離WAL等の残件を区別。70未確認は既存UI上「未確認」として扱う契約。公開配布の承認ではない。個人利用の検証APKと一般配布の用途を区別し、正式公開/データ更新/main統合/署名を独断で開始しない。
公開repoの記録は匿名化を徹底。端末serial、profile/host user名、実fixture/座席/メモ、画面/XML/生ログ、個人情報、秘密をcommitしない。現在treeのLocal10匿名化は過去公開commit/branchの削除を意味しない。履歴rewrite/branch削除/visibility変更/Temp削除policy回避禁止。既存一時ファイルを無断削除しない。新規一時ファイルは必要最小限。実行制約を記録。
ユーザーが本指示を渡した場合、固定開始SHAを祖先とするcodex-work/local-11への資料のみ通常commit/pushを許可。同名branchがあれば履歴保護。main/Cloud/Local01〜10/codex-instructions/候補/配信branch変更、force push/merge/PR/release/Actions起動禁止。workflowでpush起動なら保留。git diff --check、staged diff/個人情報チェック、製品/test/config/data blob不変、remote SHA一致、保護branch不変、clean確認。
日本語で最終APK、実機確認結果と証拠、画面取得可否、残件・アプリ本体の終了可否を簡潔に報告し停止。画面取得ができない場合は同じ検証を際限なく繰り返さず、ユーザーに必要な手動確認を一つの手順で提示する。

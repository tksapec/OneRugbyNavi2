# Local 06 実機受入・残件記録

実施日: 2026-12-05 (JST)

- 指示書: `origin/codex-instructions:docs/codex/local-06.md` @ `92f3f8636c36c8585b58922c7a59322098a83fb0` (読取専用)
- 開始: `codex-work/local-05` @ `d7aed62f8209a026ce027ab7793aa3507c0000a2`
- 作業・保存: `codex-work/local-06` (開始時HEADは開始SHAと一致)
- 対象: Local05最終APKのみ。今回、製品/test/config/data変更、build、APK再生成/install/updateは実施していない。
- 実施端末: Motorola Edge 40 / Android 15 / API 35 / arm64-v8a / 1080x2400 / density override 446 dpi / font scale 1.0 / dark theme。user 0のみ。端末serial、アカウント、追加profile情報は保存していない。
- 証拠: `C:\Users\e1399\AppData\Local\Temp\OneRugbyNavi2-Local06-evidence`。アカウント、serial、実ユーザーデータを含まない画面画像をローカル保持しGitに含めない。選手一覧・選手詳細の画像は人物固有情報を含むため保存していない。端末上の一時screenshot/XMLは試験後に削除。

## 実施概要

最終APKを起動し、ホーム、日程D1/D2/D3、チーム一覧、選手一覧・検索・選手詳細、試合詳細、観戦予定、その他を通常UIで確認した。初期観戦予定一覧が空であることを確認後、試合コード `2026D10102` (埼玉パナソニックワイルドナイツ vs 浦安D-Rocks) だけを使い、合成予定1件を追加した。座席 `L06TEST-SEAT`、メモ `LOCAL06-SYNTHETIC-NOTE`、観戦済み、シーズンチケット状態のUI保存・切替を確認した。最後に当該予定の確認ダイアログを経て解除し、予定一覧が空であることを確認した。既存お気に入りは作業前後とも同じ試合・ロゴで表示された。

日程カードはD1/D2/D3で年月日・曜日・時刻を確認した。お気に入り表示中はD1タブが選択表示でもD2の試合が含まれる表示を一度確認した。既存実装がFavoritesAcrossDivisionsを有効にするため全division表示は実装上の仕様だが、division選択との関係は画面上で誤解を招かないか別途UX確認候補とする。D1/D2/D3カード、チーム一覧27チームの画面、試合詳細、ホームお気に入り試合に表示されたロゴは視認でき、欠落画像・空枠・代替プレースホルダーは見つからなかった。観戦予定カードはチーム名を文字表示し、選手カードは位置略号のavatarを表示する構成だった。これらの画面でロゴ資産が未描画という症状とは扱っていない。

選手更新は通常ボタンを1回だけ操作し、10秒後も「新しい分割版データは未公開」「従来版は現在の選手データより古いため適用しない」「現在のデータを表示」の案内と1,446人の表示が維持されることを確認した。成功更新やv2 cacheは試していない。

## U01〜U04 判定

| 課題 | 今回の判定 | 根拠・残件 |
|---|---|---|
| U01 日付・曜日・時刻 | 部分確認 | 最終APKの日程D1/D2/D3カードで `2026/12/12 (土) 12:00/14:30` 等、年月日・曜日・時刻を視認。詳細カードもチーム/会場/時刻を表示。年跨ぎ・未定時刻・別locale・拡大文字は画面未確認。既往Local05のparser testsは自動証拠。 |
| U02 共通配色 | 部分確認・要確認 | dark themeでHome/Schedule/Teams/Players/MatchDetail/AttendancePlan/Moreを視認。文字、背景、選択、警告の区別は維持。選手詳細の上部タイトルバーだけ白地・濃色文字で、他の暗色画面と視覚差を確認した。仕様上意図したnative modal色かどうかは未特定で、次回配色レビュー対象。light theme、font scale 1.3/1.5、TalkBack、別画面サイズは未実施。 |
| U03 タブと本文の整合 | **未解決 (High)** | 最終APKで再現。観戦予定一覧→「試合詳細」→Homeを選ぶとHomeタブが選択表示になる一方、本文はMatchDetailPageのまま。再度Homeでも同じ。続けてScheduleを選んだ時も詳細本文が残った。Teams/Playersでは画面遷移したが、後の操作でMore選択とAttendancePlan本文が一致しない画面も1回観察。Backで観戦予定へ戻り、もう一度Backで正しいHome本文へ戻る。データ損失・crashは観察していない。画面 `33-uat-home-tab-repro.png`、`25-detail-from-plan.png`、`26-home-from-detail.png`、`28-schedule-from-detail.png`、追加観察 `44-more-tab-stale-attendance.png`。 |
| U04 選手更新失敗 | 部分確認 | 更新操作1回後、未公開v2/旧v1拒否/既存データ表示の区別を画面上で確認し1,446人を維持。v2導入後のmanifest 404/rollback表示は端末にv2 cacheがないため未実施。成功更新、通信回復、cache保持を実機では確認していない。Local05の自動test結果は既往証拠として別表に記載。 |

### U03の根因調査

観察できた故障点はMAUI Shellのタブ選択と、Shell navigation stack上の表示ページの同期境界である。`AppShell.xaml.cs` の `OnNavigating` は `CurrentPage` が `MatchDetailPage`/`AttendancePlanPage`、sourceがShell item/section/content変更、targetが既知root、かつcancel可能な場合にroot routeへ正規化する。`BottomNavigationRoute` のunit testsは文字列routeの対応を確認するが、実際のMAUIイベントとNavigation.PushAsyncを組み合わせたintegration testではない。実機結果は、正規化処理がこの操作時に適用されないか、処理後も別stack entryがtopに残ることを示す。イベント引数とCurrentPageの実値を取得するinstrumentationは禁止されていたため、どのguardが外れたかまでは確定できない。コード変更なし。

次のコード修正許可工程では、同じ導線をMAUI integration/device testで再現し、`Navigating` source / `CurrentPage` / target route / cancellation / stack topを一回の操作で記録してから、Shell route正規化とPushAsync stackの責任境界を修正する。helper unit testだけの成功を実機受入条件にしない。

## 合成データと端末保全

- 開始時: 観戦予定0件を画面で確認。
- 作成: 上記のsynthetic fixture 1件のみ。seat/note/attended/season-ticket各UI状態を操作し、予定一覧の表示を確認。
- 削除: 試合名を再確認してUIの確認ダイアログで解除。終了時の予定一覧は空。
- お気に入り: Homeに既存の花園近鉄ライナーズ vs レッドハリケーンズ大阪と2ロゴを作業前後で確認。
- `adb install`, uninstall, `pm clear`, DBアクセス、app-private data抽出、cache削除、設定変更、他profile操作、障害注入はなし。
- BackでHomeへ戻りランチャーに出てから同じactivityを再表示する操作は行ったが、app PIDは変わらずprocess recreationではなかった。合成seat/noteなどのprocess death後保持は未確認。

## A01〜A15 累積判定

| ID | 今回の判定 | 累積根拠・未完了 |
|---|---|---|
| A01 | 部分確認 | 空一覧から合成予定1件を登録。seat/note/attended/season-ticketを設定し、内部画面遷移後も表示を確認。UI解除後に空一覧。process death後・cache更新前後は未確認。 |
| A02 | 未解決 / High | Local01のstale fixture安全性全条件やRepository読込失敗は未試験。関連U03のdetail→Home/Scheduleでタブ表示と本文の不一致を最終APKで再現。Home/Backから回復するが根本解決ではない。 |
| A03 | 部分確認 | D1/D2/D3通常fixture、年月日・時刻・ロゴを確認。5カテゴリ網羅、同一match codeで別対戦、Replacement/Otherは未確認。 |
| A04 | 未実施 | Repository読込エラー注入・DB比較は禁止範囲。 |
| A05 | 部分確認 | seat/note/attended/season-ticketを保存・一覧で再表示し、合成fixtureのみ削除。cache refresh/process recreation前後の保持は未確認。 |
| A06 | 部分確認 | 選手1,446件、検索AJ、選手詳細、更新失敗/旧データ拒否の案内を確認。更新ボタン1回のみ。遅延/二重操作/成功/通信回復なし。 |
| A07 | 部分確認・自動証拠 | 端末のv2 cacheなし。Local05でmanifest 404・rollbackの分類とv2 envelope/marker不変を自動testした記録あり。実機v2導入後404/rollbackは未実施。 |
| A08 | 部分確認 | 現行schedule cache上でD1/D2/D3を表示。offline切替、通信遮断/回復、連続更新、API24は未実施。 |
| A09 | 部分確認・自動証拠 | Homeお気に入り、日程各division、Teams、MatchDetailでロゴ表示を目視。Local05では27 team resolver tests pass。破損logo/cache fallbackは未実施。 |
| A10 | 部分確認・不一致あり | Home/Schedule/Teams/Players/More/MatchDetail/AttendancePlan/PlayerDetailを表示。Backで復帰、アプリBackでlauncherに戻って再表示。U03のtab/content不一致があるためnavigation受入不可。process recreation/全stack/未処理例外ログ検査なし。 |
| A11 | 未実施・別工程 | 旧APK migration、backup/restore、SQLite整合性は本工程の禁止範囲。 |
| A12 | 部分確認 | 1080x2400、density446、font1.0、darkのみ。PlayerDetailの白い上部バーを記録。light/拡大/TalkBack/別APIなし。 |
| A13 | 未実施 | 条件固定の3回計測、cold/warm、jank/RAMなし。画面応答時間の数値は取得していない。 |
| A14 | 確認・再installなし | Local05最終artifactとuser0 installed baseのhash/size一致を開始前に確認。今回install/updateなし。 |
| A15 | 未実施・別工程 | WAL/active-reader/rollback/power-loss fault injectionなし。隔離DB fixtureと事前保全・復元計画が必要。 |

過去の自動検証 (Local05記録): C# 513 passed / 0 failed / 0 skipped、Python 29 passed、analyzer exit 0 (workspace診断案内あり)、Android Debug build/Release publish成功、27 team logo resolver tests。これらは今回再実行しておらず、今回の実機結果を代替しない。今回のrepository変更はdocsのみなのでtest/buildは不要・未実施。

## 残件・優先度

1. **High / 受入blocking:** U03 shell tab/body mismatch。次のコード変更・MAUI integration/device reproduction承認が必要。回避はBackで元ページをpopし、Homeに戻ってからtabを切替えること。Home/Schedule選択だけで画面遷移が成立したと扱わない。
2. **Medium / 表示確認:** dark themeのPlayerDetail上部タイトルバーのlight surface。設計意図・palette適合のレビューを次回UI修正工程で確認。
3. **P0/P1隔離試験:** A02 stale fixture安全性、A03同code別対戦、A04読込エラー、A05 process recreation/cache-refresh、A07 v2-after-install 404/rollback、A08 offline/recovery、A09破損画像cache、A11 migration/backup、A15 WAL/rollback。各々専用fixture/旧版/別承認を要する。
4. **P2:** A12 light/scale/TalkBack/別画面・API、A13定量性能測定。必要な端末設定変更はユーザー自身が行う。測定は同一APK・同一条件・3回程度で方法と生値を残す。
5. **データ公開:** Local05候補データとv2は今回変更していない。既知のlegacy source gap 2件とv2未公開を維持。選手候補事実の出典確認、配信branch/正式データの承認、正式署名・配布、main統合は別工程。
6. **正式release:** Debug署名APKで受入したのみ。正式署名/配布・release作成・PR/mergeは未実施、別承認が必要。

## Superpowers・レビュー・Git

- Superpowersを使用: `using-superpowers`, `writing-plans`, `systematic-debugging`, `verification-before-completion`。
- 独立コードレビューはなし。今回製品コード変更がなく、独立レビュー対象は必要ないと判断。U03の証拠と既存コードの読み取りによるデバッグ記録であり、独立レビューとは扱わない。
- ユーザー指定: GPT-6 Luna / Low。今回の実行環境から実効model/reasoning設定を独立取得できないため、実効値は確認不能。委任・subagentなし。
- GitHub Actionsは実行していない。開始時workflow fileなし。製品/test/config/dataファイルは変更なし。保存対象はLocal06の記録資料のみ。

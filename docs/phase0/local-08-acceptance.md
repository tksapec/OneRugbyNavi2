# Local 08 累積受入表

対象APK: SHA-256 `B3658C588AE60378340E34E38B5B331877610CE77D383C429496AA609767DA2F`、32,620,970 bytes。`com.tksapec.onerugbynavi2` 1.0.0/code10000。Motorola Edge 40 / Android 15 / API35 / arm64 / 1080x2400 / density446。user 0のみ。既往=Local05〜07の記録、今回=Local08に観測、auto=自動test証拠。部分確認を全受入PASSへ拡張しない。

## A01-A15

| ID | 優先 | 判定 | 累積証拠と残件 |
|---|---|---|---|
| A01 | P0 | 部分確認 | 既往Local06/07とLocal08直前にseat/note/attended/season-ticketを通常UIで設定・再表示。online Schedule更新およびPID変化を伴う通常Recents終了/再起動後もUI保持を確認。今回の合成1件はMore予定一覧の対象名を確認して解除し、空一覧を確認。cache-only削除、DB比較はしていない。 |
| A02 | P0 | 部分確認 | Local07のnavigation修正証拠と今回のMore→観戦予定→Schedule rootを確認。Repository failure、stale fixture同code安全性は未確認。 |
| A03 | P0 | 部分確認 | ScheduleでD1/D2/D3の代表fixture、日付/時刻、複数clubを確認。全5カテゴリ、同一match codeの異対戦fixture、Replacement/Otherは未確認。 |
| A04 | P0 | 未実施 | Repository error injection/DB比較は隔離fixtureなし。通常端末で故障注入していない。 |
| A05 | P0 | 部分確認 | UI保存・画面再表示・online更新・通常process recreation後の保持を既往Local08実測として確認。今回解除後に空表示を確認。direct DB/cache-only条件なし。 |
| A06 | P1 | 部分確認 | 既往の一覧1,446人、検索、詳細、更新操作、未公開v2/legacy拒否を維持。今回の3回zero-result UI観測は2,596/2,653/2,652 ms (ADB/UIA込み)。成功更新・通信回復は未確認。 |
| A07 | P1 | 部分確認・auto既往 | Local05 v2 cache保全testsの記録あり。端末に候補v2 cacheなし。実機404/rollbackは未確認。 |
| A08 | P1 | 部分確認 | 今回Light modeを含めScheduleの日付/時刻と代表fixtureを確認。font scale拡大、機内mode/回復、API24は未確認。 |
| A09 | P1 | 部分確認 | 既往Local07でHome/Schedule/Teams/MatchDetailの複数logoと27 resolver testsを確認。今回もLightのSchedule/MatchDetailを代表確認。ただしHome起点の予定詳細で`?`表示の既往観測があり、route差を解消できていない。broken cache fallbackは未確認。 |
| A10 | P1 | 部分確認 | Local07のMore起点3回、Schedule detail、tab/Backの結果を維持。今回More→観戦予定→ScheduleでSchedule root表示を確認。Home→plan detail→各tab、連続tab、全route、例外log網羅は未確認。 |
| A11 | P1 | 未実施・別工程 | Migration、backup/restore、DB integrity試験なし。 |
| A12 | P2 | 部分確認 | Local07 Darkに加え今回LightでHome/Players/modal/Schedule/MatchDetail/Teams/More/AttendancePlanを代表確認。font scale 1.0のまま。1.3/1.5、TalkBack、別解像度・折返しstressは未確認。 |
| A13 | P2 | 部分確認 | 今回warm tabとzero-result UIの各3回、およびprocess meminfo 3回を観測。起動cold/warm比較、frame/jank、peak RAM、allocation、scroll性能は未測定。端末/UIAutomator込みの経過時間でアプリ単体性能値ではない。 |
| A14 | P0 | 確認 | APK artifactとuser0 installed base SHA-256一致、package/version/min/targetを確認。再build/reinstallなし。正式signing、別API/ABIは対象外。 |
| A15 | P1 | 未実施・別工程 | WAL/active reader/rollback/power-loss条件なし。 |

## U01-U04・navigation・logo

| 項目 | 判定 | 今回/既往証拠 |
|---|---|---|
| U01 年月日 | 部分確認 | Scheduleで`2026/12/12 (土)`、`2026年12月12日 (土)`と時刻を確認。locale差、拡大文字時の折返しは未確認。 |
| U02 共通配色 | 部分確認 | Local07 Darkと今回Lightのfilter/player detail modal、主要画面を確認。代表状態でテーマ追従を確認したが、全state/アクセシビリティcontrastの測定ではない。 |
| U03 画面遷移 | 指定範囲で確認 | 今回More→観戦予定一覧→Schedule選択で日程rootと選択tab一致を確認。Local07のMore→detail→Home 3回、Schedule detail→Home、Back、各tab証拠も有効。全route網羅ではない。 |
| U04 更新失敗 | 既往部分確認 | Local06/07で未公開v2/legacy拒否と保持表示を確認。今回公開/endpointを変えておらず、新規failure injectionなし。 |
| Team logos | 部分確認 | Local07 Homeお気に入り2logo、Schedule/Teams/MatchDetailの表示と27 resolver testsを維持。今回Schedule/MatchDetailを確認。一方、Home起点plan detailで対象D2 fixtureのlogoが`?`となる既往観測があり、原因・再現性は未確定。よって「欠落なし」とは結論しない。 |

## 端末設定・合成データ保全

- Light表示検査はユーザーが設定。確認後ユーザーがDarkへ復帰し、読み取り結果`Night mode: yes`。font scale 1.0。端末設定は作業者が変更していない。
- font scale拡大と機内modeについてユーザー回答は「変更できない」。当該状態での確認は未実施。
- 今回の合成予定1件だけを確認dialogで解除し、予定一覧空を確認。既存お気に入りとHomeの既存fixtureは維持。user 0のみ。
- `pm clear`、uninstall、force-stop、DB直接操作、他profile参照、cache削除、設定変更はなし。個人情報を含む画像はGit外で確認・削除し、画面XMLも一時利用後削除。

## リリースとの関係

端末で許可された通常操作と候補統合testは完了したが、全受入完了・正式リリース可を意味しない。未実施の隔離故障/migration/WAL/API24、font/accessibility、logo疑義、データ事実・再配布権、配信経路、debug署名等を踏まえ、現時点はrelease blocked。詳細と次の一括ゲートは[release-readiness-local-08.md](release-readiness-local-08.md)。

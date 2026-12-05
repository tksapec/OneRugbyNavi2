# Local 06 実機・成果物受入表

対象APKはLocal05最終APK SHA-256 `A3891720C74EC62F0B9B0A74B7443EC85AD6D8F8508540FE8020A063D2CA1725`、31,936,804 bytes。端末user0のinstalled base APK hash/sizeと一致を今回開始時に確認。package `com.tksapec.onerugbynavi2` 1.0.0/code10000。Android15/API35 / arm64-v8a / 1080x2400 / density446 / font1.0 / dark theme。install・build・test suiteは今回行っていない。

「今回手動」は最終APK・本ターンの実画面、「既往」はLocal05以前の記録、「自動」はLocal05の自動test、「未実施」は今回評価していない。`PASS` は今回の範囲の結果であり、部分確認を全受入完了に拡張しない。

## A01-A15

| ID / 優先度 | 判定 | 証拠・残り |
|---|---|---|
| A01 / P0 | 部分確認 (今回手動) | 空一覧を確認後、synthetic match `2026D10102` 1件にseat/note/attended/season-ticketを設定。画面間移動後に表示し、この1件だけを確認dialog経由で解除。process recreation/cache refresh後は未確認。 |
| A02 / P0 | **未解決 High (今回手動)** | plan→MatchDetail→HomeでHome tabが選択されてもMatchDetail本文が残る。再度Homeでも同じ。Scheduleでも本文が残る。詳細 `local-06.md`。stale fixture安全性・Repository failureは未実施。 |
| A03 / P0 | 部分確認 (今回手動) | D1/D2/D3 card、日付・時刻・会場・チームlogos。Favorites表示はAcrossDivisions設定により他division fixtureを含む。全5カテゴリ、同一match codeで異対戦fixtureなし。 |
| A04 / P0 | 未実施 | Repository error injection/DB hashは対象外。 |
| A05 / P0 | 部分確認 (今回手動) | plan fieldsが通常のページ移動後も表示。cache refresh/process death前後の保持・DB comparisonなし。 |
| A06 / P1 | 部分確認 (今回手動) | player list 1,446、query `AJ`、profile表示。updateを1回押し10秒待機。未公開v2・旧v1拒否・current data表示が残った。successful refresh/offline/recovery/delayed request未実施。 |
| A07 / P1 | 部分確認 (自動・既往) | 実機にv2 cacheなし。Local05 automated current/previous envelope/marker preservation tests記録あり。実機v2 404/rollback表示未確認。 |
| A08 / P1 | 部分確認 (今回手動) | D1/D2/D3 schedule display。offline/recovery、API24、連続refresh未実施。 |
| A09 / P1 | 部分確認 (今回手動+自動既往) | Logos shown on Home favorites, D1/D2/D3 schedule, Teams, MatchDetail. Local05 27 team resolver tests pass. Corrupt-cache/fallback未確認。 |
| A10 / P1 | 部分確認・navigation不一致 | Home/Schedule/Teams/Players/More/MatchDetail/AttendancePlan/PlayerDetail displayed; Back returned. U03 tab/body mismatch reproduces, so navigation acceptance fails. Process recreation/log review未実施。 |
| A11 / P1 | 未実施・別工程 | Migration, backup/restore, DB integrity not tested. |
| A12 / P2 | 部分確認 (今回手動) | Dark, font 1.0, screen 1080x2400 only. PlayerDetail top bar uses light surface; light/scale/TalkBack/other screens 未確認。 |
| A13 / P2 | 未実施 | Cold/warm, UI jank, RAM, 3-run measurement not taken. |
| A14 / P0 | 確認 (hash preflight) | Installed base hash/size matched Local05 final artifact. No install/update this task. |
| A15 / P1 | 未実施・別工程 | WAL/active reader/rollback/power-loss test not performed. |

## U01-U04 / ロゴ

| 項目 | 判定 | 証拠 |
|---|---|---|
| U01 年月日表示 | 部分確認 | Final APK schedule D1/D2/D3 cards show full year/month/date/day/time. Locale/large font/unset time not visually tested. |
| U02 配色 | 部分確認・要確認 | Dark theme common screens visually consistent overall. PlayerDetail title bar is white; intent not known. Light theme/font scaling/TalkBack not tested. |
| U03 navigation | 未解決 High | Selected Home/Schedule tab can disagree with MatchDetail body. Reproduced twice. Back returns to AttendancePlan and next Back to Home. |
| U04 update error | 部分確認 | One normal update tap; screen retained unpublished v2/older v1 rejection message and 1,446 existing players. No v2 cache, successful update or network failure injection. |
| Team logos | 確認範囲で欠落なし | Home favorite, D1/D2/D3 cards, team list, MatchDetail showed both team logos where the UI renders logo images. Attendance card is text-only; player cards show position initials. No blank/broken logo observed. |

## 端末状態・データ保全・制約

- user0 only; no install/update/uninstall, `pm clear`, app-private data extraction, DB/cache deletion, settings changes, other profile access, fault injection, or external publishing.
- One synthetic plan was removed using the app's confirmation UI; final plan list empty. Existing favorite remained visible with both logos.
- Evidence images live in `C:\Users\e1399\AppData\Local\Temp\OneRugbyNavi2-Local06-evidence`; not tracked in Git. Player list/profile captures were not retained because they contain person-specific data. Device serial and account details are omitted.
- Local05 historical C# 513/0/0, Python 29 pass, analyzer exit 0, Debug build/Release publish, 27 logo resolver tests are historical only; no suite/build was rerun.
- Overall final product acceptance is **not complete** while U03 High remains unresolved. This docs-only Local06 recording can be committed/pushed; no product fix, APK regeneration, or reinstall is authorized by this task.

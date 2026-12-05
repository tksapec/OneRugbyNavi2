# Local 07 実機・成果物受入表

対象は最終APK SHA-256 `B3658C588AE60378340E34E38B5B331877610CE77D383C429496AA609767DA2F`、32,620,970 bytes。applicationId `com.tksapec.onerugbynavi2`、1.0.0/code10000。user 0のinstalled baseとSHA/size一致。Motorola Edge 40 / Android 15 / API35 / arm64-v8a / 1080x2400 / density446 / font1.0。Dark mode。user 0以外のprofileは見ていない。

`今回手動`はLocal07最終APKで実施、`既往`はLocal05/06記録、`自動`はテスト結果を表す。部分確認を全受入PASSに拡張しない。

## A01-A15累積

| ID / 優先度 | 判定 | 根拠・残件 |
|---|---|---|
| A01 / P0 | 部分確認 | Local06でseat/note/attended/season-ticketを通常UIで保存・再表示。Local07は合成予定1件を追加し、最終確認後その1件を解除して空一覧を確認。process death/cache update後の保持は未確認。 |
| A02 / P0 | 部分確認 | U03のtab/body不一致は診断・修正・最終APKでの同条件回帰を完了。stale fixture同code safetyとRepository failureは未試験。 |
| A03 / P0 | 部分確認 | D1/D2/D3の日付/時刻と複数fixture、logoを確認。全5カテゴリ、同一match codeの異対戦fixture、Replacement/Otherは未確認。 |
| A04 / P0 | 未実施 | Repository error injection/DB比較は専用fixtureなし。 |
| A05 / P0 | 部分確認 | Local06でseat/note/attended/season-ticketを保存し、通常画面遷移後に再表示。process recreation/cache refresh後は未確認。 |
| A06 / P1 | 部分確認 | 1,446人の選手一覧・検索・詳細、通常update操作と未公開v2/legacy拒否表示はLocal06で確認。成功更新/通信回復は未実施。 |
| A07 / P1 | 部分確認・自動既往 | Local05 v2 cache保全tests記録あり。端末にv2 cacheがなく、実機404/rollbackは未実施。 |
| A08 / P1 | 部分確認 | Scheduleの日付表示と複数divisionを確認。offline切替・回復・API24は未実施。 |
| A09 / P1 | 部分確認・自動既往 | 最終APKのHomeお気に入り、Schedule、Teams、MatchDetailでlogo表示。27 resolver testsは全suiteに含む。壊れたlogo/cache fallbackは未確認。 |
| A10 / P1 | 部分確認 | Local07最終APKでMore→plan detail→Homeを3回成功、Schedule detail→Home、Schedule section表示、More detail→plan list→More root Back、5 tab選択を確認。全route・process recreation・例外ログ網羅は未確認。 |
| A11 / P1 | 未実施・別工程 | Migration、backup/restore、DB integrity未試験。 |
| A12 / P2 | 部分確認 | 最終APK dark modeでPlayerFilters/PlayerDetail modal barを確認。Light modeはシステムテーマ切替をユーザーへ依頼中。font scale/TalkBack/別画面サイズ未確認。 |
| A13 / P2 | 未実施 | cold/warm・RAM/jank・3-run性能測定なし。 |
| A14 / P0 | 確認 | 最終APK package/version/signer/API/ABIを検証。user 0 installed base hash/size一致。 |
| A15 / P1 | 未実施・別工程 | WAL/active reader/rollback/power-loss試験なし。 |

## U01-U04・logo

| 項目 | 判定 | 根拠 |
|---|---|---|
| U01 年月日表示 | 部分確認 | Schedule cardsで`2026/12/12 (土)`等の年月日/曜日/時刻を確認。曖昧日・locale/拡大文字は未確認。 |
| U02 共通配色 | 部分確認 | PlayersPageの2 modalから固定色を除去し共通theme styleへ統合。最終APK dark画面で絞り込み・選手詳細barが暗色paletteと一致。Light mode確認待ち。 |
| U03 画面遷移 | 今回対象経路は確認 | Local06のstale画面証拠と診断traceの再入順を根拠に修正。最終APKでMore起点3回、Schedule詳細、Back、各タブを確認。全navigation acceptanceを網羅した扱いにはしない。 |
| U04 選手データ更新失敗 | 既往部分確認 | Local06で未公開v2/legacy拒否と既存一覧保持を確認。Local07はデータ・配信を変更せず、新しい失敗注入なし。 |
| Team logos | 確認範囲で欠落なし | 最終APK Homeお気に入り2logo、Schedule fixture、Team一覧、MatchDetailを目視。27 team resolver tests passを含む全suite。全cache障害時fallbackは未確認。 |

## 端末データ・証拠

- 合成fixtureは1件のみ追加。最終APK受入後、fixture名を確認した解除dialogから当該1件だけ解除し、予定一覧の空表示を確認。既存Home favoriteとその2 logosは維持。
- APK上書きは user 0 だけ。`pm clear`、uninstall、DB/cache消去、private data抽出、他profile操作、system theme/font/TalkBack設定変更はしていない。
- local evidenceは`C:\Users\e1399\AppData\Local\Temp\OneRugbyNavi2-Local07-evidence`に保存しGitへ含めない。player detailの一時画像は確認後削除。端末serial/user dataは記録しない。
- system themeはDark。Light mode検査のためシステムテーマをユーザー自身で切り替えるよう依頼中。切替完了前はU02/A12を全完了にしない。

## 全体判定

U03の指定経路は最終APKで3回連続一致し、直接Schedule詳細、戻るstack、5 tab表示も確認した。U02 Dark modeの修正は実機確認したがLight modeを待っている。A01-A15の非対象・隔離試験やアクセシビリティ/性能を含む全体受入は未完了。

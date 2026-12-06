# Local 05 実機・成果物受入表

実施記録は[`local-05.md`](local-05.md)。未実施・部分確認は全項目PASSを意味しない。対象はAndroid 15/API35のユーザー指定端末、操作はuser 0・合成fixtureのみ。

## APKと端末ゲート

| 項目 | 判定 | 根拠 |
|---|---|---|
| APK更新許可 | 確認 | user 0 installとprofile共有package code更新の影響についてユーザー承認済み。 |
| package/version/API/ABI | 確認 | `com.tksapec.onerugbynavi2`, 1.0.0/10000, min24/target37, arm64-v8a/x86_64。 |
| 署名 | 確認 | Android Debug signer SHA-256 `9a1d8803e3cbb684d32692f2a246a9f8d63f17350855c405e63f56c736bfe8bc`。Local03 signerと一致。 |
| user 0 install | 成功 | `adb install -r --user 0` がSuccess。修正版install後、端末のinstalled base APK SHA-256も上記APKと一致。初版は起動時null-color crashを発見し、修正publish後に再install。 |
| APK | 修正版を生成・照合 | `bin/Release/net11.0-android/OneRugbyNavi2-v1.0.0.apk`, 31,936,804 bytes, SHA-256 `A3891720C74EC62F0B9B0A74B7443EC85AD6D8F8508540FE8020A063D2CA1725`。publishコピー・user 0 installed base APKとSHA/size一致。 |
| license/ABI stores/logos | 確認 | `assets/LICENSES.txt` 26,425 bytes / SHA-256 `146eda24abf115f7839547c6f23737cb8e4e5421c2593e42bd713ee29bf8467c`; arm64-v8a/x86_64 assembly stores; APK内team/logo画像31件。 |
| データ保全 | 適合 | uninstall、pm clear、DB直接操作、app-private data extraction、cache消去なし。合成予定1件のみUIで追加/削除。 |
| 追加profile | 不操作 | profile UI/dataへの操作なし。 |

## U01-U04

| 課題 | 判定 | 実機/自動検証 |
|---|---|---|
| U01 日付・曜日・時刻 | 部分確認 | 日程カードに年月日・曜日・時刻が表示された。D1/D2 cardsで年付き日付と時刻を視認。日付parserは曖昧候補・年跨ぎ・locale・未定/不正時刻をunit test。狭い画面/拡大文字は未確認。 |
| U02 semantic colors | 部分確認 | dark themeのHome、Schedule、Team、Players、MatchDetail、AttendancePlanを視認。日付、注意文、選択、本文と背景のrolesが維持されることを確認。light theme/system-size/TalkBackは未確認。色pair contrast tests pass。 |
| U03 tab後のstale detail | 修正・確認 | U04のreview finding対応前APKで同じ追加→MatchDetail→Homeを実機確認し、Home内容と合成予定カードへの遷移を視認。予定を削除し空一覧を確認。最終APKは後述のとおりinstall/hash一致を確認したが、screen lock後で画面表示は未確認。U03コードはreview finding対応で変更していない。 |
| U04 選手更新失敗 | 部分確認 | v2公開manifestは404、v1は同梱より古いため適用しない表示。画面は1,446人の既存データを保持。追加review finding対応で、v2導入後の404/rollback時の分類文言とcache不変を自動テスト。端末に導入済みv2世代はないため両状態の表示は未確認。実通信障害/復旧は未注入。 |
| ロゴ表示 | 部分確認 | Homeのお気に入り試合、D1/D2日程、チーム一覧でロゴ表示を目視。全27チームのbundled resolver test pass。Player avatarは選手略号表示でありteam logo欠落として扱わない。 |

## A01-A15

| ID | 判定 | 根拠/残件 |
|---|---|---|
| A01 | 部分確認 | 既存予定なしを画面確認し、合成予定1件を作成後に削除。座席/メモ/観戦済み/シーズンチケットは試していない。 |
| A02 | 修正・確認 | stale detailを再現、原因をShell global routeとPushAsyncの積み重ねに特定。root-route normalize実装。最終修正版で同じ追加→詳細→Home切替を確認し、予定削除後に一覧が空であることを確認。 |
| A03 | 部分確認 | D1とD2の通常カードと日付表示を確認。D3/全カテゴリ網羅は未実施。 |
| A04 | 未実施 | 障害注入を禁止・実施せず。 |
| A05 | 部分確認 | 合成予定の追加後、ホームの次の観戦予定表示を確認。通常再起動/キャッシュ操作後保持は未確認。 |
| A06 | 部分確認 | 1,446選手の表示と正確な未公開/古いremoteの案内を確認。成功更新・通信復帰は未確認。 |
| A07 | 部分確認 | v2 manifest 404と古いv1拒否はsource/test確認。v2導入後の404/rollback時の文言・cache保全も自動テスト。実機は現行データを保持。 |
| A08 | 部分確認 | 日程画面でfixture表示、カテゴリ切替を一部確認。オフライン/通信復帰は未確認。 |
| A09 | 部分確認 | Home/Schedule/Team画面でロゴを視認、27 team resolver tests pass。破損cache/fallbackは未確認。 |
| A10 | 部分確認 | Home、Schedule、Teams、Players、MatchDetail、AttendancePlanを表示。全画面のBack/連続遷移は未確認。 |
| A11 | 未実施 | DB migration/backup/restore/WALの直接検査は禁止または別承認範囲。 |
| A12 | 部分確認 | 1080x2400 / font scale 1.0 / dark themeのみ。light、倍率/TalkBack、別画面サイズは未確認。 |
| A13 | 未実施 | 性能計測は範囲外。 |
| A14 | 確認 | user 0へAPK上書き成功。profile共有コード更新を含む既承認操作。 |
| A15 | 未実施 | WAL/active reader/電源断の故障注入は対象外。 |

## APK最終値

APK SHA-256 `A3891720C74EC62F0B9B0A74B7443EC85AD6D8F8508540FE8020A063D2CA1725`; size 31,936,804 bytes。publishコピーと端末installed base APKのSHA/size一致。署名SHA-256 `9a1d8803e3cbb684d32692f2a246a9f8d63f17350855c405e63f56c736bfe8bc`。Local03 baselineの証明書store 2 thumbprintsを維持。user `.android/debug.keystore` は2,618 bytes、UTC mtime `2026-05-01 04:27:33`で変更なし。

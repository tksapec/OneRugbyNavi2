# Local 04 受入チェック表

実施記録と今回の停止判断は[`local-04.md`](local-04.md)。本書の「未実施」「停止」はPASSではない。

## install前ゲート

| 条件 | 結果 | 証拠/判断 |
|---|---|---|
| 指定APKの存在、size、SHA-256 | 確認 | Local03 artifact 31,920,420 bytes、SHA-256 `E7169FBB516FB9FDBEA14EE1F4CB8E50F0CB5E285D6377E77539A786D0B4018D` |
| package/version/API/ABI/署名 | 確認 | `com.tksapec.onerugbynavi2`, `1.0.0`/10000, min24, target/compile37, arm64-v8a/x86_64, Debug cert `9a1d8803e3cbb684d32692f2a246a9f8d63f17350855c405e63f56c736bfe8bc` |
| 端末API/ABI互換 | 確認 | Android 15/API35、arm64-v8aを含む |
| 専用試験端末 | ユーザー指定 | USB debugging実機1台 |
| 対象packageが未導入 | **不成立 (再確認済み)** | 初回`pm path`に加え、ユーザー申告後の`pm list packages --user 0`と`dumpsys package`がinstalledを報告。追加profileでもinstalled=true |
| install判断 | **停止** | `adb install`を実行しない。起動・操作・署名照合・既存データ調査もしない |

## A01〜A15実施状態

| ID | 優先度 | 今回の判定 | 残作業 |
|---|---:|---|---|
| A01 | P0 | 未実施 | 合成予定seat/note/attended/season-ticketのUI保持を、画面再表示・通常再起動・cache操作後に確認 |
| A02 | P0 | 未実施 | stale詳細画面と他画面からの更新/解除を確認 |
| A03 | P0 | 未実施 | 同match codeの別fixture、D1/D2/D3/Replacement/Otherを合成ケースで確認 |
| A04 | P0 | 未実施 | 専用環境でのみ読込失敗を再現。障害注入の別承認が必要 |
| A05 | P0 | 未実施 | 通常UIのcache操作前後に予定情報が維持されることを確認。DB全消去は禁止 |
| A06 | P1 | 未実施 | 選手初回ロード/更新中の離脱・復帰、重複操作、成功/失敗を確認 |
| A07 | P1 | 未実施 | v2 unavailable時の許可済みfallbackを自然に観察。candidate revision11は公開しない |
| A08 | P1 | 未実施 | 専用端末上でoffline/復帰とseason切替。network設定はユーザー操作が必要 |
| A09 | P1 | 未実施 | 自然な画像fallback/再取得を観察。破損cacheの用意は別承認 |
| A10 | P1 | 未実施 | 起動、画面navigation、戻る、background/foreground等を確認 |
| A11 | P1 | 未実施・別承認 | 旧APKからのupdate/migration、backup/restore。旧版上書き不可 |
| A12 | P2 | 部分確認 | 今回は画面条件(1080x2400 physical、446 dpi override、font scale 1.0)のみ。UI/TalkBack未確認 |
| A13 | P2 | 未実施 | 同端末・同条件で起動/日程/検索/scroll/memoryを測定 |
| A14 | P0 | 停止 | 既存target packageを検出。新規installに必要なpackage不存在条件を満たさない |
| A15 | P1 | 未実施・別承認 | WAL/active-reader/rollback試験用の隔離fixtureと保全計画が必要 |

## 再開時の安全条件

1. 対象packageが存在せず、OS backup等で既存データが復元される可能性のない専用端末または既存の隔離Emulatorを準備する。既存端末から本アプリを削除して空けない。
2. USB debuggingを有効にし、同時接続対象を一意にする。ADBからAPI、ABI、screen/density/font scale、対象package不存在を読み取る。serialは記録に含めない。
3. Local03の同一APK path、SHA-256、署名、package/version/API/ABIを再照合する。どれか不一致ならinstallしない。
4. 1〜3が全て成立したときだけ、対象を明示した通常の`adb install <apk>`で新規installする。`-r`、downgrade、uninstall、`pm clear`、権限/root変更、端末設定変更はしない。
5. 合成データだけでA01〜A10、A12、A13を可能な範囲で実施し、各行に日時(JST)、期待/実結果、証拠path、制約を記録。アカウント・個人情報・実座席情報・生ログを保存しない。
6. A11/A15、障害注入、TalkBack以外の端末設定変更、旧APK導入/上書きは別途計画・許可を得てから行う。検証後もアプリは削除しない。

ユーザーから端末UI上で対象アプリが見当たらないとの申告があったためPackage Managerを再照合した。通常のアプリ一覧に見えない状態でも端末内ユーザー/profileではinstalled=trueと報告されたため、対象を削除・無効化せず停止した。今回、2〜6の端末変更操作は実施していない。ADBの読み取り確認のみ。

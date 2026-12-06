# Local 04 受入チェック表

実施記録は[`local-04.md`](local-04.md)。本書の「未実施」「部分確認」は全項目PASSを意味しない。実機はAndroid 15/API35、APK SHA-256 `E7169FBB516FB9FDBEA14EE1F4CB8E50F0CB5E285D6377E77539A786D0B4018D`。

## APK・端末ゲート

| 条件 | 結果 | 根拠 |
|---|---|---|
| Local03 APK path/size/hash | 確認 | 31,920,420 bytes、SHA-256は上記。publishコピーと同一。 |
| package/version/API/ABI/署名 | 確認 | `com.tksapec.onerugbynavi2`, 1.0.0/10000, min24 target/compile37, arm64-v8a/x86_64, Android Debug cert SHA-256 `9a1d8803e3cbb684d32692f2a246a9f8d63f17350855c405e63f56c736bfe8bc` |
| 端末条件 | 適合 | Android15/API35、arm64-v8a、1080x2400、density override446 dpi、font scale1.0 |
| 既存package検出 | 確認 | Package Managerはuser0および追加profileに既存packageを報告。 |
| 更新許可・install | 実施 | ユーザーが上書きを許可。既存APKをuser0へ`adb install -r`し`Success`。追加profileへの操作なし。 |
| 既存データの破壊操作 | なし | uninstall/`pm clear`/DB直接操作/既存予定編集なし。合成予定のみUIから解除。 |

## A01〜A15

| ID | 優先度 | 今回の判定 | 残作業・制約 |
|---|---:|---|---|
| A01 | P0 | 部分確認 | 合成seat/note/attended/season-ticketをUIで作成し、画面再表示・日程再表示後の表示を確認。最終解除、一覧空、再起動後ホームの予定なしを確認。再起動前の保持/キャッシュ操作後は未確認。 |
| A02 | P0 | 部分確認・要調査 | 予定解除後一覧は空だが、ネスト画面からタブ操作時に遷移元詳細表示が残る現象を一度確認。再起動後は正常。条件/根因確定と同条件再現が必要。 |
| A03 | P0 | 部分確認 | D1/D2/D3の日程カテゴリ切替を確認。5カテゴリすべて、同match code別fixtureは未確認。 |
| A04 | P0 | 未実施 | 読込障害の注入なし。 |
| A05 | P0 | 部分確認 | 画面再表示と日程再表示後の合成項目表示を確認。キャッシュ操作後/DB比較なし。 |
| A06 | P1 | 部分確認 | 選手検索/一覧を表示。画面には更新失敗表示。離脱復帰/重複操作/成功確認なし。 |
| A07 | P1 | 未実施 | v2 unavailable時のfallbackは未確認。候補revision11は公開せず。 |
| A08 | P1 | 部分確認 | 通常の日程シーズン表示/更新操作。オフライン復帰、network設定変更なし。 |
| A09 | P1 | 部分確認 | 日程/チーム画面のロゴ表示。画像fallback/破損cache/再取得なし。 |
| A10 | P1 | 部分確認 | 起動、home/schedule/detail/attendance/team/player/otherを表示。通常再起動後home表示確認。background/process recreation網羅なし。 |
| A11 | P1 | 部分確認・範囲制限 | 許可後に同一versionCode APKを更新。install成功、metadataとお気に入り表示確認。DB byte比較/backup/restore/migration整合性は未確認。 |
| A12 | P2 | 部分確認 | API35/画面1080x2400/density446/font1.0で複数画面の表示を目視。TalkBack/focus順/別倍率・APIなし。 |
| A13 | P2 | 未実施 | 定量性能計測なし。 |
| A14 | P0 | 完了 (上書き許可後) | APKと端末の適合を照合し、user0 install `Success`。追加profileへ操作せず。 |
| A15 | P1 | 未実施・別工程 | WAL/active-reader/rollback/障害試験なし。隔離fixtureと保全計画が必要。 |

## 試験後の状態

- 合成試験予定だけをアプリUIから解除し、観戦予定一覧が空であることを再表示後にも確認。
- アプリを通常終了(Back)してランチャーから再度起動。ホームは「観戦予定なし」を表示し、元のお気に入り次試合も引き続き表示。
- スクリーンショットはローカルTempに保存しGitには含めない。端末serial、ユーザー情報、実データを記録していない。
- A02現象の調査以外に今回の製品修正はない。重大度・再現性が確定していないため、製品不具合と断定せず要調査として扱う。

## 継続条件

1. A02は同じ導線で再現確認し、ネストnavigationとtab遷移後の画面stateを調査する。製品コード変更は別承認。
2. A01/A05の通常再起動・アプリ内cache操作後保持、A03の全カテゴリ/同code別fixtureは合成データで確認する。
3. 選手更新失敗、network recovery、fallback、画像異常は自然に安全再現できる範囲のみ確認し、候補revision11公開、通信改変、障害注入はしない。
4. A11の完全な移行/backup検証とA15は旧APK/隔離fixture/復元計画の別工程。TalkBack/倍率/他OS/API追加検証はユーザーの操作または対象環境が必要。

## Git

記録は`codex-work/local-04`に保存。製品/test/data変更なし。開始SHAを祖先とする通常commit/push、remote一致とclean確認を行う。force push/merge/PR/release/GitHub Actionsは行わない。

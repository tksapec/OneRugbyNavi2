# Local 09 実機受入記録

実施日: 2026-12-05 (JST)

## 対象端末・APK

- 端末: Motorola Edge 40 (`motorola_edge_40`)、Android 15 / API 35、arm64、1080x2400。
- ADB 接続: device状態を確認。Android user 0のみを操作し、端末IDとprofile表示名は記録しない。
- APK: `com.tksapec.onerugbynavi2` 1.0.0 / code 10000、min API 24、target API 37、arm64-v8a / x86_64。
- local artifact SHA-256 `12F5CF25A4347FD1FA6E0058B0B3A49BFC1BB3E361BA60D0D63BFEBF67345643`。debug signer SHA-256 `9a1d8803e3cbb684d32692f2a246a9f8d63f17350855c405e63f56c736bfe8bc`。
- install前のuser 0 APK SHA-256はLocal07 artifactと同じ`B3658C588AE60378340E34E38B5B331877610CE77D383C429496AA609767DA2F`。package/version/signer一致を確認後、ユーザー許可済みの`adb install -r --user 0`が成功した。
- ロック画面迂回は行わず、`mInputRestricted=false`を確認。システムテーマ・フォント・ネットワーク設定は変更していない。
- manifestは`allowBackup=true`だが、既存`backup_rules.xml`はdatabaseとSQLite file/WAL/SHM/journalを除外し、既存`data_extraction_rules.xml`はcloud backupとdevice transferの両方で同じ除外を持つ。アプリ/data設定は変更していない。
- install後にuser 0のbase APKをpullして再検査し、installed SHA-256 / 31,940,900 bytesがlocal artifactと完全一致、signerも同じことを確認。

## UI回帰

合成試合を日程画面から観戦予定へ1件登録し、Home予定カードとMore予定一覧に表示されることを確認した。両画面から開く試合詳細でホーム/ビジター双方のロゴを確認し、More一覧からの解除後は予定が空になり、Homeの予定表示も空へ戻った。既存のお気に入り表示は維持された。

予定一覧では座席・メモ・観戦済み・シーズンチケット状態を通常UIから操作し、再表示後も同じ合成予定へ保持されることを確認した。詳細画面の解除後、More一覧とHomeが空でも、保持stack上のSchedule詳細は古い解除ラベルを一時表示した。Schedule一覧から同じ詳細を開き直すと追加ラベルへ更新された。この再現がLocal10のU06調査対象となった。古い状態のまま削除操作はしなかった。

Teams一覧で初期表示範囲の6/27チームのbadge/logoを目視確認した。27チームすべての個別表示は確認していない。操作後、合成予定をUIから解除し、Homeで予定なしと既存お気に入りの表示を確認した。
## 範囲外・未確認

- API 24、アクセシビリティ/TalkBack、font scale変更、特殊な壊れたcache/database、DB WAL/電源断、故障注入は未実施。
- Team一覧は初期画面に見える6/27 badgeを確認。未表示19チームの画面表示を全件確認したとは扱わない。
- 合成予定の追加・表示・編集・解除は通常UI経由のみ。DB/cacheの直接読み書き、`pm clear`、アンインストール、force-stop、他profile操作は行っていない。
- この確認はdebug署名APKの端末受入であり、正式リリース受入、配信、署名承認ではない。

独立レビューはLocal09差分と証跡をread-only確認。Critical / High / Mediumなし。Low: `AttendancePlanStore.CreateMatchDetailPageAsync`のcache-hit/fallbackのresolver転送を自動testが直接固定しない。実機でHome plan cardとMore cache-hitを確認し、mapper fallbackはunit testで確認した。MAUI app layerをCore-only testへ導入しないため今回の実装修正はしない。Low stale Schedule labelと条件付きdelete guardの証跡は上記に記載。

端末操作はuser 0の通常UIに限定。既存予定・favoriteへ変更はなく、終了時Home表示で合成予定なしと既存favoriteの継続表示を確認。

画面/XMLとpullした検証APKの一時ファイルはTemp領域に残存している。削除は実行policyで拒否され、回避していない。Git追跡対象外であり、端末固有識別子や個人情報を含む可能性がある。

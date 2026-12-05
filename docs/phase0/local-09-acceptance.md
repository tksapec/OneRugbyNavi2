# Local 09 実機受入記録

実施日: 2026-12-05 (JST)

## 対象端末・APK

- 端末: Motorola Edge 40 (`motorola_edge_40`)、Android 15 / API 35、arm64、1080x2400。
- ADB device: `ZY22H7V26L`。Android user 0 (`suna`)のみ操作。user 10のデータは参照していない。
- APK: `com.tksapec.onerugbynavi2` 1.0.0 / code 10000、min API 24、target API 37、arm64-v8a / x86_64。
- local artifact SHA-256 `12F5CF25A4347FD1FA6E0058B0B3A49BFC1BB3E361BA60D0D63BFEBF67345643`。debug signer SHA-256 `9a1d8803e3cbb684d32692f2a246a9f8d63f17350855c405e63f56c736bfe8bc`。
- install前のuser 0 APK SHA-256はLocal07 artifactと同じ`B3658C588AE60378340E34E38B5B331877610CE77D383C429496AA609767DA2F`。package/version/signer一致を確認後、ユーザー許可済みの`adb install -r --user 0`が成功した。
- ロック画面迂回は行わず、`mInputRestricted=false`を確認。システムテーマ・フォント・ネットワーク設定は変更していない。
- manifestは`allowBackup=true`だが、既存`backup_rules.xml`はdatabaseとSQLite file/WAL/SHM/journalを除外し、既存`data_extraction_rules.xml`はcloud backupとdevice transferの両方で同じ除外を持つ。アプリ/data設定は変更していない。
- install後にuser 0のbase APKをpullして再検査し、installed SHA-256 / 31,940,900 bytesがlocal artifactと完全一致、signerも同じことを確認。

## UI回帰

合成fixtureはD2 / `2026D20103`、2026-12-12 13:00、日本時間、マツダスカイアクティブズ広島 vs 川越狭山セコムラガッツ。端末に観戦予定がない状態をHome表示で確認してから、日程画面の当該試合詳細で1件だけ登録した。

| 経路・操作 | 結果 |
|---|---|
| Homeの次の観戦予定 | fixtureが次回予定として表示。両logo (Mazda Skyactivs Hiroshima / Kawagoe Sayama Secom Ruguts)が画像で表示。既存のお気に入り試合とは別カードで、時刻順に表示。 |
| Home予定カード → 詳細 | 正しいfixture ID・名称・日付の詳細を開いた。詳細からBackで抜けた後、別tabへ通常移動できた。 |
| More → 観戦予定一覧 | fixtureが1件だけ表示され、座席/メモ編集、観戦済み、シーズンチケット、解除の操作が表示された。 |
| More予定一覧 → 詳細 | 同じfixture detailを開いた。画面上の左右に両logoが表示され、節・試合情報も保たれた。戻る操作でMoreの観戦予定一覧へ復帰。 |
| Schedule D2 → 同じfixture detail | D2 / 2026-12-12 13:00のfixtureを選び、同じfixture detailと両logoを確認。観戦予定解除後、保持stackにあった古いSchedule detailは一度「観戦予定から解除」を表示した。BackでSchedule一覧へ戻り同じfixture detailを開き直すと「観戦予定に追加」へ更新。 |
| 座席・個人メモ | `Local09SeatSynthetic` / `Local09NoteSynthetic`をUI入力し、保存後に一覧へ戻ると両方が同じ予定に再表示された。 |
| Teams | 27チーム一覧を開き、初期表示のDIV1 6チームのbadge/logo画像を目視。すべて表示されていた。27件全件の逐次スクロール確認はしていない。 |
| 合成fixtureの解除 | 対象名を確認dialogで再確認し、観戦予定から解除。観戦予定一覧が空になることを確認。Homeは「観戦予定なし」に戻り、既存のお気に入り試合/両logoは引き続き表示された。 |

Home plan cardとMore/detailの画像表示を実画面で確認。Schedule起点detailの画像も実画面で確認した。操作後の合成予定は解除済み。既存favorite予定は変更していない。

### 残った表示不整合

More側で合成予定を解除した直後、既にstack上に保持されていたSchedule detailが古い状態ラベルを一時表示した。More一覧は空でHomeも「観戦予定なし」、同じSchedule fixture detailをBack後に開き直すと「観戦予定に追加」に直った。古いdetailのactionは実行せず、他の記録・予定へ操作していない。独立レビューでは保持ページが前回表示時の状態を持つことが観測と整合し、repositoryのfixture / `updatedAt`条件付き解除がstale snapshotからの削除を防ぐことを確認した。画面の再活性化時refresh不足に伴うLow UI残件であり、発生頻度は未調査。release受入前にHome/Schedule/More間の同一状態表示を再評価する。

## 範囲外・未確認

- API 24、アクセシビリティ/TalkBack、font scale変更、特殊な壊れたcache/database、DB WAL/電源断、故障注入は未実施。
- Team一覧は初期画面に見える6/27 badgeを確認。未表示19チームの画面表示を全件確認したとは扱わない。
- 合成予定の追加・表示・編集・解除は通常UI経由のみ。DB/cacheの直接読み書き、`pm clear`、アンインストール、force-stop、他profile操作は行っていない。
- この確認はdebug署名APKの端末受入であり、正式リリース受入、配信、署名承認ではない。

独立レビューはLocal09差分と証跡をread-only確認。Critical / High / Mediumなし。Low: `AttendancePlanStore.CreateMatchDetailPageAsync`のcache-hit/fallbackのresolver転送を自動testが直接固定しない。実機でHome plan cardとMore cache-hitを確認し、mapper fallbackはunit testで確認した。MAUI app layerをCore-only testへ導入しないため今回の実装修正はしない。Low stale Schedule labelと条件付きdelete guardの証跡は上記に記載。

端末操作はuser 0の通常UIに限定。既存予定・favoriteへ変更はなく、終了時Home表示で合成予定なしと既存favoriteの継続表示を確認。

画面証跡画像/XMLとAPK hash確認用のpull fileは作業中Tempへ生成した。自作した個別ファイルのみ削除を試みたがexecution policyが拒否したため回避せず残した。Git追跡対象外で、対象prefixは`OneRugbyNavi2-Local09-*`および`onerugby-local09-installed-base.apk`である。

# Local 12 受入記録

実施日: 2026-12-06 (JST)

## 自動・artifact確認

| 確認 | 結果 | 根拠 |
|---|---|---|
| C#全テスト | PASS | 551 passed、failed 0、skipped 0。revision 11 candidate manifestを指定。 |
| Python tests | PASS | 29 passed。 |
| Analyzer / vulnerable package scan | PASS | analyzer verify成功。4 projectで脆弱packageなし。 |
| Debug / Release build | PASS | clean Debug build、clean Release publish成功。 |
| APK metadata / signature / payload | PASS | package、version、API、ABI、permission、backup exclusion、署名、license、両ABI store payloadを確認。 |
| user 0 APK上書き | PASS | 最終再build APKのインストール成功。installed base APK SHA-256 `e48960fdf0939518f822d1f663cd23edba3957a935668bfd58c28e6b7c839146` はlocal Release APKと一致。 |

## 画面受入

| 確認 | 結果 | 根拠 |
|---|---|---|
| More → 観戦予定 → 別tab → Moreでメニューroot | 未確認 | 画面hierarchy/foregroundを取得できず。 |
| AttendancePlan / Ranking / Infoの明示Back | 未確認 | 実画面を取得できず。 |
| Android Back、同tab選択、他tab stack保持 | 未確認 | Shell/Android上での操作未成立。 |
| U06追加/解除/取消、合成予定の後片付け | 未実施 | 合成予定は作成していない。 |
| Home/Schedule/Moreのlogoとfavorite表示 | 未確認 | 今回APKで目視していない。 |
| 既存予定・favorite保持 | 未確認 | 端末データを読み取らず、変更もしていない。 |
| 通常アプリ内の選手データ更新 | 未実施 | アプリ画面を操作できず。revision 11 / 1,451人 / 27 teamsは画面上未確認。 |

端末画面の確認はここで終了した。座標推測、実データ抽出、app DB/cacheへの直接操作は行わない。

## ユーザー手動確認手順

インストール済みLocal12 APKをuser 0で開き、次を通常操作で確認してください。既存の予定/favoriteは触れず、予定操作が必要なら既存予定にない試合の合成予定1件だけを使い、最後にその予定を解除してください。

1. その他メニューから「観戦予定」を開き、別tabへ移ってから「その他」を選ぶ。その他メニューが表示されることを確認する。
2. その他から「ランキング」「アプリ情報」をそれぞれ開き、別tabへ移動し、その他へ戻る。その他メニューが表示されることを確認する。
3. RankingまたはInfoから戻った先のtabに以前の画面履歴があれば、その履歴が維持されることを確認する。
4. 観戦予定、Ranking、Infoの「戻る」ボタンとAndroid Backを確認する。観戦予定がHome起点なら元のHomeへ戻ることを確認する。
5. 可能なら合成予定1件で追加、一覧表示、詳細状態、解除確認dialogの取消、実解除を確認する。終了時に合成予定だけが残っていないことを確認する。
6. Home、日程詳細、観戦予定から両team logo、favorite状態と既存予定が維持されることを確認する。
7. その他から選手データの確認・更新を実行し、公開revision 11へ更新できること、1,451人・27 teams、検索/絞り込み後の表示を確認する。

結果は合格/不合格/確認できないだけで共有し、画面、端末ID、fixture名、個人情報は送らないでください。手動確認が完了するまで、実機画面受入とアプリ内データ更新は未完了です。

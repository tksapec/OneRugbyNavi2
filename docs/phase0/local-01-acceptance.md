# Local 01 実機受入表

Local 01の一括実行結果と固定apk基準は[`local-01.md`](local-01.md)を参照。以下は実機での次回受入用。APK install/updateは、対象APK hash/署名/version/package、端末、既存アプリ/DB保全策を確定した後に別途明示承認を受けるまで実施しない。全て合成データを基本とし、実ユーザーDB、個人情報、機密ログを証拠に含めない。

| ID / 優先度 | 前提・操作 | 期待結果 | 証拠 | 実行区分 |
|---|---|---|---|---|
| A01 / P0 | 合成観戦予定を作りseat/note/attended/season-ticketを設定。詳細を閉じて再表示。 | 全fieldと更新時刻が保持される。 | 前後DB比較、匿名化画面記録 | 手動 + DB |
| A02 / P0 | 保存済みplan詳細を開いたまま他画面から候補更新。古い画面へ戻り追加/解除、明示編集/解除を確認。 | stale画面から別fixture操作不可。plan詳細の明示操作は正しく反映。 | 画面録画、操作時刻、前後DB | 手動 |
| A03 / P0 | 同一match codeでhome/awayが異なるfixtureだけを残す。D1/D2/D3/Replacement/Otherで反復。 | 他対戦の誤登録/誤解除なし。 | categoryごとのfixture/DB記録 | 手動 + DB |
| A04 / P0 | 隔離fixtureでRepository読込エラー。通常試合詳細の操作を試す。 | 保存値を保持し、ボタン無効とエラー状態を表示。 | 匿名化Logcat、画面記録、DB hash | 手動 |
| A05 / P0 | cache更新・cache-only削除前後のschedule-user DBを比較。 | cache tableのみ変わりattendanceはseat/note/attended/season-ticketを含め不変。全DB削除はしない。 | schema/tableごとの前後比較、backup hash | 手動 + DB |
| A06 / P1 | 選手初回ロード/更新を遅延させ、離脱・復帰、二重操作、成功・失敗、offline・復帰を試す。 | UIが凍結せず、復帰時に検索/filter/list/error/button状態が同期。 | 動画、匿名化Logcat、時刻 | 手動 |
| A07 / P1 | v2 unavailableを隔離fixtureで再現。現行ポリシーで許可されたv1 fallbackだけ確認。 | fallback由来を識別でき、revision11 candidateを公開・採用しない。 | UI状態、匿名化ログ | 手動 |
| A08 / P1 | API24と現行OSでoffline起動、season変更、連続更新、部分/全失敗、通信復帰。 | 保存状態保持、失敗通知、retry後回復。 | OS/API、APK hash、ログ | 手動 |
| A09 / P1 | 隔離cacheに破損logo/画像を用意してR01/C08 fallbackと再取得を確認。 | fallback表示、破損cacheを再利用せず、再取得成功後に更新。 | 画面、cache前後hash、ログ | 手動 |
| A10 / P1 | home/team/match/ranking/settings/favoritesを初回・空・失敗状態で操作し、background/foreground/process recreation。 | navigation、表示状態、戻る操作が整合し未処理例外なし。 | 画面記録、匿名化Logcat | 手動 |
| A11 / P1 | 専用端末で旧版から更新、SQLite migration、rollback/backup/restore、backup exclusionを確認。 | 予定/favorite保持。失敗時に旧DB/有効backupを保全。 | 旧新version、hash、前後DB | 手動・別途事前承認 |
| A12 / P2 | 小/大画面、font scale 1.0/1.3/1.5、TalkBackで検索/登録/解除/navigation。 | 文字切れ/重なり/操作不能、focus/read order欠落なし。 | 端末dp/density/font scale、動画 | 手動 |
| A13 / P2 | 同じ端末/条件でcold/warm起動、日程描画、検索、scroll/jank、peak RAM/GC、同期中応答を反復測定。 | 条件と生値を記録し複数回比較。累積allocationとpeak RAMを区別。 | 計測表、端末条件 | 手動計測 |
| A14 / P0 | install前にAPK package/version/API/ABI/SHA/署名と端末OS/API/ABI、既存アプリ状態、DB/旧APK保全計画を照合。 | 不一致・署名差なら停止。別途明示承認前にinstall/overwrite/uninstall/data操作なし。 | hash/署名結果、端末匿名ID、保全計画 | 手動・別途事前承認 |
| A15 / P1 | 専用DB fixtureでWAL/active reader、file lock、アクセス拒否、rollback。 | transaction後に一貫した状態。元DBとsidecarを保全。 | fixture hash、前後row、匿名化ログ | 自動/手動、専用隔離環境・別承認 |

**証拠保存:** 実施日時(JST)、端末OS/API/modelを匿名化、画面サイズdp/density/font scale、APK SHA-256・署名fingerprint、再現手順、期待/実結果、匿名化したログ、DBの合成fixture hashを記録する。端末serial、アカウント、実データ、tokenを保存しない。

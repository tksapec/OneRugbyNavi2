# Local 10 受入記録

実施日: 2026-12-05 (JST)

## 対象

- APK: `com.tksapec.onerugbynavi2` 1.0.0/code 10000、min API 24、target/compile API 37、arm64-v8a/x86_64。
- SHA-256: `2BA0CD7D6245817DD2DBF725AC8FC679F52597ED4C843E34C5A5B0CFAB9AAD35`、31,944,996 bytes。
- signer SHA-256: `9a1d8803e3cbb684d32692f2a246a9f8d63f17350855c405e63f56c736bfe8bc`。
- 端末条件: Motorola Edge 40、Android 15/API 35、arm64、1080x2400。Android user 0のみ。

## 結果

| 確認 | 結果 |
|---|---|
| artifact package/version/API/ABI、hash、署名 | PASS。APK実物とrelease outputを照合。 |
| user 0 install/update | PASS。`adb install -r --user 0`成功。共有package codeのprofile間更新可能性はユーザー許可済み。 |
| installed APK | PASS。user 0 base APKをmemory streamでhashし、local artifactと一致。 |
| launch | PASS。user 0 launcher起動要求成功し、package processがforeground。 |
| U06最終APKのSchedule→More→解除→保持detail、約3回 | 未確認。画面階層/表示を取得して操作できるUI harnessが利用不能。 |
| 逆方向追加、Home/Back/同tab、cancel、seat/note/attended/ticket/favorite保全 | 未確認。画面確認できないため新規合成予定は作成していない。 |
| 最終APKのHome/More/detailロゴ表示 | 未確認。Local09の既往実機確認と既存testは保持するが、Local10 APKの目視確認とは扱わない。 |
| user0の初期状態/終了状態 | 新たな予定操作なし。Local10中にDB直接アクセス・他profile操作なし。 |

旧Local09 APKの診断ログでは、Moreから予定解除後、Shell `Navigated`で保持detailがcurrentとなってもdetailの`OnAppearing`/読込/ボタン更新が発生しないことを観測した。修正後は`Shell.Navigated`からdetail refreshを要求する。実装と自動testは通過したが、最終APKの上記UIフローは画面内容を読み取れないためPASSにしていない。

## 受入境界

端末のPIN/ロック回避、設定変更、force-stop、pm clear、uninstall、DB/cache直接操作、他profileへの操作は行っていない。スクリーンショット/XMLはLocal10で作成・保存していない。Local09の一時画面/XML/pull APKはローカルTemp領域に残るが、実行policyにより削除できなかった。過去の公開commit/branchは書換えておらず、従来の識別情報が公開履歴に残る可能性がある。今後の記録には端末ID、profile名、host user名、実予定値、画面/XMLを含めない。

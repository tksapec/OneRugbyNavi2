# Local 11 受入記録

実施日: 2026-12-05 (JST)

## APK・端末の非侵襲確認

- 使用対象: Local10 worktree内の既存Release APK。再build/reinstallなし。
- local APK: 31,944,996 bytes、SHA-256 `2BA0CD7D6245817DD2DBF725AC8FC679F52597ED4C843E34C5A5B0CFAB9AAD35`。
- package/version: `com.tksapec.onerugbynavi2` / 1.0.0 / code 10000、min API 24、target/compile API 37、arm64-v8a/x86_64。
- signer: debug signer SHA-256 `9a1d8803e3cbb684d32692f2a246a9f8d63f17350855c405e63f56c736bfe8bc`。APK metadataと署名検証に成功。
- ADBで接続1台、user 0 package pathありを確認。インストール済みbase APKをmemory streamでhashし、bytesとSHAがlocal artifactに一致。
- 端末はawake/unlocked。user 0でアプリを前面起動し、foregroundを確認。
- 端末設定、app data、既存予定、お気に入り、他profileは変更していない。新規合成予定も作成していない。

## 画面取得と回帰

| 確認 | 結果 | 根拠 |
|---|---|---|
| UIAutomator hierarchy取得 | 確認不能 | `uiautomator dump /dev/tty`はexit 0だがhierarchy/XMLを返さなかった。 |
| 既存Windows screen mirror | 利用できず | `scrcpy` commandなし。Android Studio appは登録されていたが対象windowなし。 |
| U06: Schedule detail保持→More解除→戻り | 未実施 | 画面を読めず状態を見ながら操作できないため中止。 |
| U06: 逆方向追加、dialog取消、metadata保全 | 未実施 | 合成予定は作成していない。 |
| U05: Home/More/Schedule詳細の両logo | 未確認 | Local09での既往確認はあるが、Local10 APKでの目視証拠はない。 |
| U03: More/Home/Schedule/Backと画面一致 | 未実施 | 今回の画面遷移は確認できなかった。 |
| 既存お気に入り・予定の保全 | 変更なし | UI/DBの内容を読み取らず、端末データは操作していない。 |

画面内容を取得できないため、推測tapや一時XML/screenshot保存は行わず、画面調査をここで終了した。過去のLocal10 code/tests/build結果は[Local10記録](local-10.md)に分離し、今回の最終APK UI PASSとして流用しない。

## 手動確認待ち

U06/U05/U03の操作順と結果入力欄は[Local11実施記録](local-11.md)の「手動受入手順」にまとめた。手動確認が完了するまで最終APKの通常画面受入とアプリ本体の終了判定は保留とする。ユーザー報告が届かない場合も未確認のまま扱う。

画面写真、XML、raw Logcat、端末ID、profile名、host user名、fixture名/ID、座席/メモ値は本記録に含めない。Local10以前の端末・画面artifactはローカルTempに残存するが、Local11で参照・削除していない。既往公開commit/branchの匿名化はしておらず、過去記録にあった識別情報が公開履歴に残る可能性がある。

全C# suite、Python、analyzer、脆弱性検査、Debug/Release buildは指示により再実行していない。コード、test、APK、設定は変更していない。

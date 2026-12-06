# Local 03 APKの実機受入準備

本資料は静的な受入準備を記録する。端末へのinstall/update、既存appの上書き、uninstall、`pm clear`、端末設定変更、データ抽出、障害注入、正式署名・配布は本指示の範囲外であり、未実施。

## 対象artifactと確認済み条件

| 項目 | Local 03確認値 |
|---|---|
| APK | `bin/Release/net11.0-android/publish/com.tksapec.onerugbynavi2-Signed.apk` |
| SHA-256 / size | `E7169FBB516FB9FDBEA14EE1F4CB8E50F0CB5E285D6377E77539A786D0B4018D` / 31,920,420 bytes |
| package/version | `com.tksapec.onerugbynavi2` / `1.0.0` (`10000`) |
| SDK | min API 24、target/compile API 37 |
| ABI | `arm64-v8a`, `x86_64` |
| signer | Android Debug certificate SHA-256 `9a1d8803e3cbb684d32692f2a246a9f8d63f17350855c405e63f56c736bfe8bc` |
| License notice | APK内`assets/LICENSES.txt`はsourceと一致、26,425 bytes / SHA-256 `146eda24abf115f7839547c6f23737cb8e4e5421c2593e42bd713ee29bf8467c` |
| 端末 | `adb devices -l`は空。実機/Emulator未接続。 |

この署名はCloud APKのdebug signerと異なる。既存appへのupdate可否が確認できない場合は停止し、署名不一致を解消するために既存appを削除しない。Release publish時の署名検査は成功したが、正式配布鍵・正式配布権は別工程。

## 端末準備と安全ゲート

1. 別途指定・承認されたUSB端末、または隔離Emulatorを用意。Android 7/API24の最小条件と現行Androidの代表端末を含める。OS/API/ABI/画面サイズ/density/font scaleのみを非侵襲的に記録する。
2. APK SHA-256と端末上のpackage/version/署名をinstall前に照合。旧版APKとユーザーDBの保全手順を確認する。不一致・不明点があればinstallを止める。
3. 別途明示承認後、合成データでLocal01のA01〜A15を実施する。実ユーザーデータ、アカウント、機密ログを使わない。
4. UI、TalkBack、offline/失敗/復帰、season変更、旧版migration、WAL、backup/restoreを記録し、期待結果と実結果を照合する。Cloud/Windows静的検査を実機正常動作の証拠に置き換えない。
5. 端末install/update/uninstall、アプリ削除、`pm clear`、端末設定変更、データ抽出、障害注入、正式署名/配布はユーザーの別承認なしに実施しない。

## 未確認

- 端末install、起動、画面/操作、TalkBack、回転/画面サイズ、通信offline/復帰。
- 端末上での旧版更新、SQLite migration/WAL、backup/restore、アプリ更新失敗時の既存DB保全。
- Emulator/device API24実動作。Emulatorもdeviceも接続されていない。

作業全体の検証値と履歴は[`local-03.md`](local-03.md)を参照。

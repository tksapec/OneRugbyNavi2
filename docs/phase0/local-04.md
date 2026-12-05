# Local 04 — Android実機受入確認

実施日: 2026-12-05 (JST)

- 指示書: `docs/codex/local-04.md` @ `b80458419ede20fffc14c864a91889a8b4115a1b` (読取専用)
- 開始: `codex-work/local-03` @ `13807cbbc973b0bc7b685c8f873e243118690423`
- 検証基準: `codex-work/batch-20` @ `4086ad91ff2d02b17c60303ada746d1eefc635ca`
- 選手候補 (読取専用): `player-data-review/2026-12-02` @ `55949e0b6ac47d35fecfc2286908eed0f1d4d57c`
- 作業・保存: `codex-work/local-04`
- 端末: ユーザー指定のUSBデバッグ実機。Git記録にはserialを含めない。

## 判定

APK静的条件と端末の基本条件を読取確認した。対象package `com.tksapec.onerugbynavi2` が端末に既に存在することをADB package pathで確認したため、指示書の安全ゲートに従って新規installは中止した。既存アプリの起動・操作も行っていない。署名やversionを調べて上書き可否を判断することもせず、アプリ/packageの既存状態に変更を加えていない。

この実機ではA01〜A13/A15の受入操作は未実施であり、合格判定はない。A14は既存package検出のためinstall停止となった。新規install許可は既存アプリを上書きする許可を含まないため、ユーザーの「既存アプリの上書き・削除及び既存データ変更禁止」を優先した。

## APK照合

Local03で検証済みのAPKを再buildせず読み取った。

| 項目 | 実測値 |
|---|---|
| APK | `C:\Users\e1399\source\repos\tksapec\OneRugbyNavi2-local-03\bin\Release\net11.0-android\OneRugbyNavi2-v1.0.0.apk` |
| size / SHA-256 | 31,920,420 bytes / `E7169FBB516FB9FDBEA14EE1F4CB8E50F0CB5E285D6377E77539A786D0B4018D` |
| 同一性 | `publish/com.tksapec.onerugbynavi2-Signed.apk` と同size・同SHA-256 |
| package / version | `com.tksapec.onerugbynavi2` / `1.0.0` (`10000`) |
| min / target / compile API | 24 / 37 / 37 |
| APK ABI | `arm64-v8a`, `x86_64` |
| 署名 | Android Debug、certificate SHA-256 `9a1d8803e3cbb684d32692f2a246a9f8d63f17350855c405e63f56c736bfe8bc` |
| permissions | `INTERNET`, `ACCESS_NETWORK_STATE`, MAUI dynamic receiver permission |

APK SHA-256、package/version/API/ABI、署名fingerprintを専用SDKの`apksigner`/`aapt`で確認した。Local03で記録されたAPK内LICENSES、backup除外ruleの確認結果は[`local-03.md`](local-03.md)を参照。本作業ではAPKを変更していない。

## 端末の安全な読取確認

- ADBでonline状態のUSB実機を1台検出。
- Android 15 / API 35。
- ABI list: `arm64-v8a, armeabi-v7a, armeabi`。APKにarm64 ABIあり。
- `wm size`: 1080x2400 physical。
- `wm density`: physical 400 dpi、override 446 dpi。override基準の概算画面は約387x861 dp。
- system `font_scale`: 1.0。
- `pm path com.tksapec.onerugbynavi2`: package存在を確認。アプリpath、既存データ、app一覧、serialは記録に保存していない。
- 専用SDK rootのADBを使用。追加SDK/端末設定変更、app起動、install/update/uninstall、`pm clear`、権限変更、実データ抽出、通信状態変更、障害注入は実施していない。

ADBの読み取りコマンドが返したpackage pathだけで既存packageの存在条件は満たされるため、その時点でアプリに対する操作を終了した。既存のアプリデータがあるかどうかを別途読みに行っていない。

### ユーザーによるアンインストール申告後の再確認

ユーザーから「端末にはありません」と連絡を受けて再照合したが、同じ接続端末のPackage Managerは`pm list packages --user 0`で対象packageを返し、`dumpsys package`でもユーザー0と追加profileの両方を`installed=true`と報告した。`pm path`もAPK pathを返した。ランチャーで見えない状態とpackage manager上の未導入は一致していない。対象package不存在ゲートは引き続き不成立のため、install、起動、既存profile/app dataの調査・削除を行わず停止した。端末serial/profile名/個人データは記録しない。

## A01〜A15受入表

「未実施」は合格を意味しない。Cloud/Windowsの自動test結果をAndroid実機結果に代用していない。

| ID / 優先度 | 判定 | 実施結果・根拠 |
|---|---|---|
| A01 / P0 | 未実施 | 通常UIでの合成観戦予定作成・保持確認は行わず。安全ゲート停止。 |
| A02 / P0 | 未実施 | stale page / 競合操作は行わず。 |
| A03 / P0 | 未実施 | 同code別fixture・5カテゴリの端末操作なし。 |
| A04 / P0 | 未実施 | 読込障害の注入なし。 |
| A05 / P0 | 未実施 | cache更新/削除及びDB比較なし。 |
| A06 / P1 | 未実施 | 選手更新・離脱復帰・二重操作なし。 |
| A07 / P1 | 未実施 | v2 unavailable / v1 fallbackの実機確認なし。 |
| A08 / P1 | 未実施 | offline・season切替・通信復帰操作なし。端末network設定も変更せず。 |
| A09 / P1 | 未実施 | 画像cache/破損再現なし。 |
| A10 / P1 | 未実施 | アプリ起動、画面navigation、background/process recreationなし。 |
| A11 / P1 | 未実施・別承認 | 旧版update/migration/backup restoreは対象外。旧APK上書きなし。 |
| A12 / P2 | 部分確認 | 端末の画面サイズ/density/font scaleのみ読取。実UI、focus、TalkBack、他font scaleは未確認。 |
| A13 / P2 | 未実施 | app起動・性能計測なし。 |
| A14 / P0 | 停止 | APKは基準hash/署名/API/ABIに適合。端末はAPI35/arm64。既存target packageを検出したためinstall安全ゲート不成立、installせず。 |
| A15 / P1 | 未実施・別承認 | WAL/active reader/rollback/障害試験なし。 |

## 次に必要なこと

A01〜A10、A12、A13を通常の新規installで進めるには、対象packageが未導入であり、既存データのrestore可能性がないことが確かな専用試験端末または既存の隔離Emulatorを指定・準備する。USB debuggingを有効にしたその環境でADB上の対象を一意に確認する。既存端末からappを削除して空ける方法は本指示では許可されず、実施していない。

A11/A15は旧APK・合成DB fixture・保全/rollback計画を用意した別承認工程。TalkBack、別画面条件/API、performance matrix、install前提の全画面操作も今回の端末では未確認。重大不具合は検出・再現していないが、アプリを起動していないため実機動作に関する品質判断はできない。

## Git・制約

このbranchには本資料と受入表の補足のみを保存する。製品/test/config/SDK指定/選手データ/APKは変更しない。開始SHAを祖先とする通常commit/pushとし、main、Cloud、Local01〜03、instruction/data branchesは変更しない。開始時のLocal03 treeにGitHub Actions workflowは存在しなかった。

Superpowers `using-superpowers`, `using-git-worktrees`, `writing-plans`, `systematic-debugging`, `verification-before-completion`を使用。planは受入指示書そのものを実行計画とし、別plan fileは追加していない。モデル/推論設定の実効値はruntime metadataから確認不能。独立reviewerは起動していない（製品コード変更なし、記録差分のみ）。

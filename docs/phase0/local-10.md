# Local 10 実施記録

実施日: 2026-12-05 (JST)

## 結果

`codex-work/local-10`を開始SHA `888c9338103632837134ac0da9d5ec47685ad743`の子孫として作業した。指示書は`origin/codex-instructions:docs/codex/local-10.md`、確認SHA `63b8195d1b769c51ba9bd18a765816900935203f`。

Local09 APKで確認したU06の原因は、Shell tab changeから保持済み`MatchDetailPage`へ戻る場合、`Shell.Navigated`が発火しても`OnAppearing`が再度呼ばれず、観戦予定のDB状態を読み直さないことだった。More画面側で予定を解除した後も、保持されたSchedule詳細は前回の解除ラベルを表示し続けた。再起動や画面再生成に依存する問題ではなく、表示再活性化時の同期漏れとして再現した。

`AppShell.Navigated`で現在ページが試合詳細の場合に状態再読込を要求する。詳細画面は読み込み開始時に古い表示・snapshotを無効化し、読み込み中はボタンを無効化する。generation tokenで古い非同期readを拒否し、ページ内のread/writeを`SemaphoreSlim`で直列化した。mutationは1件ずつ開始し、取消・競合・例外の後に保存状態を再読込する。削除時の`SameFixture`照合と`UpdatedAtUtc`条件付きdelete、explicit stored-plan keyの削除保護は維持した。診断用コード・ログは最終差分に残していない。

U05 resolver転送テストは追加しなかった。cache-hit/fallbackの分岐はMAUI app層にあり、テストだけのために既存serviceを再構成すると今回許可された範囲を越える。Local09の実機確認と既存mapper/resolver testは維持し、この低優先度項目は未解決としてリリース資料へ記録した。

## 実装・レビュー

- 新規`AttendancePlanActionStateController`に、refresh generation、古いread拒否、失敗時停止、stored-plan route、mutation重複防止を分離した。
- 9件のcontroller testで、refresh時のsnapshot無効化、reverse completion、leave/reentry、read失敗後retry、同code別fixture、deleted stored-plan、保存snapshotのmetadata、二重mutation、refresh中mutation invalidationを確認した。
- TDD REDでは型未実装によりfocused testがcompile failureとなり、GREENでは9/9成功した。
- 独立Luna/LowレビューでMedium 1件 (例外詳細diagnostic行)を指摘。該当2行を削除し、画面上の一般エラー表示とfail-closedを維持した。再レビューで指摘解消、追加指摘なし。

## 検証

- C#全suite: 528 passed / 0 failed / 0 skipped。固定revision 11候補manifestのintegrationを含む。候補manifest SHA-256は`3921d57e6bf2936278e983bd9a976c7e7253b4de8d249809b11a39b1d1f2ec87`。
- 候補production distribution integration単独: 1 passed / 0 skipped。
- Python unittest: 29 passed。
- `dotnet format analyzers OneRugbyNavi2.sln --verify-no-changes --no-restore`: exit 0、差分なし。workspace load warning 1件。
- 4 project (app/Core/Infrastructure/tests) vulnerability query: 該当advisory 0件。
- Android Debug clean/build: 0 warning / 0 error。Release publish exit 0。
- 最終APK: `bin/Release/net11.0-android/OneRugbyNavi2-v1.0.0.apk`、31,944,996 bytes、SHA-256 `2BA0CD7D6245817DD2DBF725AC8FC679F52597ED4C843E34C5A5B0CFAB9AAD35`。package `com.tksapec.onerugbynavi2`、version 1.0.0/code 10000、min API 24、target/compile API 37、arm64-v8a/x86_64。debug signer SHA-256 `9a1d8803e3cbb684d32692f2a246a9f8d63f17350855c405e63f56c736bfe8bc`。
- `LICENSES.txt` assetは26,425 bytes、SHA-256 `146eda24abf115f7839547c6f23737cb8e4e5421c2593e42bd713ee29bf8467c`。manifest内permissionsとbackup exclusionを照合。3 product assemblyのRelease/afterlink hashは両ABIで一致し、両`assembly-store.so`内offset 16,384からのpayloadがbuild outputとbyte-identical。
- Debug keystoreとCurrentUser certificate storeのhash/countはbuild前後で不変。

## 端末と資料の制約

user 0のみへ署名一致を検証したRelease APKを`adb install -r --user 0`で更新し、インストール済みbase APKのSHA-256がlocal artifactと一致、アプリprocessがforegroundであることを確認した。端末条件はMotorola Edge 40、Android 15/API 35、arm64、1080x2400。データ消去、アンインストール、他profile操作、DB直接操作は行っていない。

最終APKでの画面遷移3回、逆方向追加/解除、cancel、metadata/favorite保全、Home/More/Scheduleのロゴ目視回帰は未完了であり、合格扱いにしない。画面階層取得は診断工程のUIAutomator native failure後に利用できず、画面内容を確認できる表示手段を確保できなかったため、状態を確かめながらのUI回帰は実施していない。したがって最終APKの実機証拠はinstall/hash/launchに限る。Local09で完了した既往の画面確認は[Local09受入記録](local-09-acceptance.md)に分離してある。

Local09 acceptance内の端末ID/profile表示名欄を一般化し、画面操作内容をfixture名・ID・座席/メモ値なしで再記述した。過去公開commit/branchは書換えていないため、従来の識別情報が公開履歴に残る。Local09の画面/XML/pull APKおよび差異監査archiveはローカルTempに残存し、削除は実行policyにより拒否された。削除回避や広範囲削除は行っていない。内容に端末識別子等が含まれる可能性があるが、本記録には値・個別pathを再掲しない。

## A01〜A15の累積判定

過去の実機/隔離環境結果は既存Local01〜09記録を正とし、本batchで成功へ繰上げない。A01はLocal09の合成予定field保持証拠を維持する。A02は旧APKでの再現とコード修正を確認したが、最終APK画面回帰未完了のため未完了。A14はartifact package/version/API/ABI/hash/signerとuser0への更新一致を確認した。A03〜A13およびA15の追加操作は今回行っていない。

次の判断対象は正式配布用途、data/logo rights、候補の未確認category・source claim、正式署名鍵、正式配信branch/version/移行である。詳細は[Local10リリース準備](release-readiness-local-10.md)を参照。

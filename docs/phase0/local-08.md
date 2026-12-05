# Local 08 実施記録

実施日: 2026-12-05 (JST)

- 指示書: `origin/codex-instructions:docs/codex/local-08.md` @ `857d553419794c14582453b9f52b92acfb7208e1` (読取専用)
- 開始: `codex-work/local-07` @ `402568ad7f7bac0dcea0de3ad4ba8a40c52ead23`
- 作業・保存: `codex-work/local-08`
- main基準: `ef71554180084bbbecc5575c14581e7a434b8f1c`
- 候補データ: `player-data-review/2026-12-02` @ `55949e0b6ac47d35fecfc2286908eed0f1d4d57c` (revision 11、読取専用)

## 作業範囲

Local07最終APKの通常UI受入、skipされていた候補配布validator統合テスト1件、累積受入表、リリース準備判定を記録した。製品コード、test、設定、選手データ、依存、SDK、version、署名、配信先は変更していない。APKの再生成・再インストール、全suite再実行、PR、main統合、release、正式データ公開はしていない。

Superpowersは`using-superpowers`、`using-git-worktrees`、`writing-plans`、`verification-before-completion`を適用した。指示書に作業計画と検証条件が具体的に定義されていたため別計画書は追加していない。資料のみの作業であり独立コードレビューは対象外。使用スキルの読み込み・適用は確認できるが、実効モデル名と推論設定を独立に取得するランタイム情報はなく、GPT-6 Luna / Low指定への一致を別証拠で検証できなかった。

## 候補データ統合テスト

候補を隔離一時領域へbinary-safeで展開し、manifest記載の全27 shardのbyte lengthとSHA-256を照合した。manifest自身のSHA-256は`3921D57E6BF2936278E983BD9A976C7E7253B4DE8D249809B11A39B1D1F2EC87`。revision 11、1,451選手、27チーム、27 shard。Python v2 validatorは成功し、代表歴の出典不足0、legacy conflict 0。構造整合性検証は個人別事実確認や再配布権の承認を意味しない。現行season registration rowのない70選手はリリース準備資料に残した。

Local07から再利用した専用.NET SDK 11.0.100と既存test出力を使用した。Local08とtest/Core/Infrastructure sourceが同一であることをhashで確認し、`--no-build --no-restore`で指定テスト1件だけを実行した。`DOTNET_GENERATE_ASPNET_CERTIFICATE=false`は当該processに限り設定した。

```text
ONERUGBY_PLAYER_DATA_CANDIDATE_MANIFEST=<candidate manifest absolute path>
dotnet test tests/OneRugbyNavi2.Core.Tests/OneRugbyNavi2.Core.Tests.csproj -c Release --no-build --no-restore -m:1 -nodeReuse:false -p:UseSharedCompilation=false --filter FullyQualifiedName~Candidate_player_data_passes_the_production_distribution_validator --logger 'console;verbosity=normal'
結果: exit 0; 1 passed / 0 failed / 0 skipped
```

Local07既往の全suite 512 passed / 0 failed / 1 skipped と今回の限定1件は別実行である。同一test基準に対する513件分の成功証拠が揃ったが、Local08で全suiteを再実行したという意味ではない。Local07に記録されたPython 29、Debug/Release build、analyzer、NuGet結果も既往証拠であり今回の実施結果に数えていない。

証明書storeは2件のまま、既存`debug.keystore`のSHA-256は`C573D3A1E21D5D1F656114393370F7F6DE02A660A8E9D9CBBF4A5FC16F241234`。証明書生成・削除・trust変更なし。candidate展開物とmain validator用一時展開物はGit外のTempに残っている。後片付けは実行環境の削除操作ポリシーに拒否されたため行えなかった。個人情報を含むスクリーンショットと端末上の一時UI XMLは確認後に削除済み。Temp残存物にAPKや端末個人情報は含めていない。

## APK・端末

- APK: Local07 artifact `bin/Local07Final/OneRugbyNavi2-v1.0.0.apk`、32,620,970 bytes、SHA-256 `B3658C588AE60378340E34E38B5B331877610CE77D383C429496AA609767DA2F`。
- package/version: `com.tksapec.onerugbynavi2`, 1.0.0 / code 10000、min API 24、target/compile API 37。
- 端末: Motorola Edge 40、Android 15 / API 35、arm64、1080x2400、density 446、font scale 1.0。user 0のみ。
- installed base APKのSHA-256を再確認しartifactと一致。再生成・再インストールなし。

### 今回の実機操作

- Light theme: Home、Players、filter modal、player detail modal、Schedule、MatchDetail、Teams、More、AttendancePlanを代表確認。modal bar/本文のlight palette、選手詳細の閉じる操作、年月日付きSchedule表示、複数divisionのclub logoを目視した。Local07のDark evidenceに今回のLight確認を追加し、U02/A12は代表画面でlight/darkの両方を確認。
- ユーザーが後でシステムthemeをDarkに戻した。ADB読み取りで`Night mode: yes`、font scale `1.0`を確認した。font scale拡大、TalkBack、機内mode切替はユーザーが「変更できない」と回答し未検証。端末設定は本作業者が変更していない。
- 選手一覧は1,446人。未一致検索3回のUIA初回観測は2,596 / 2,653 / 2,652 ms。これはADB入力とUIAutomator観測を含む端末横断値であり、アプリ固有の応答時間ではない。
- warm tab表示はTeams 3,354 / 2,979 / 2,972 ms、AttendancePlan 2,907 / 2,866 / 2,886 ms (同じくADB/UIAutomatorを含む)。単純な3回観測で、ベンチマークではない。
- Settled processの`dumpsys meminfo` 3回はNative Heap 38,986 kB、Dalvik Heap 7,691 kB、Total PSS 263,248 kB、RSS 366,210 kB、Swap PSS 136 kBで同値。ピーク値・累積allocation・jankを測定したものではない。cold start計測は未実施。
- More→観戦予定→試合詳細からScheduleを選び、Schedule側の`日程・結果` rootを表示した。Schedule一覧の年月日・時刻表示を再確認した。tab切替後の表示が選択tabと一致した。
- 受入用の合成fixture `2026D20103` (マツダスカイアクティブズ広島対川越狭山セコムラガッツ)をMoreの予定一覧から対象名を確認するdialogで1件だけ解除し、一覧の空表示を確認した。Homeに既存のお気に入りfixtureが残ることも確認した。DB直接確認や既存データの削除はしていない。
- 既往操作ではprocess PIDの変化を伴う通常Recents終了・再起動後もseat/note/attended/season-ticketがUIに残った。Online Schedule更新後も保持した。これはLocal08直前の既往Local08実測で、今回再実行したものではない。
- Local08中、Home起点の予定詳細の一画面で対象club logoが`?`表示となった一方、Schedule経由の同fixture detail/listではlogoが表示されたという既往観測がある。今回再現原因を特定できていないため、全画面のlogo欠落なしとは判定しない。Local07の確認済み表示範囲・27 resolver testsは別の肯定的証拠として維持する。

## リリース準備

現状は**リリース不可**。具体的なblockingと承認待ちは`release-readiness-local-08.md`にまとめた。少なくとも公開v2配信branch/endpoint不在、mainのv1 catalog状態とvalidator記録差異、candidate個別事実/再配布権、正式署名・version、mainとの差分レビュー・統合承認が未完了。v2公開、main、正式鍵、配布状態を変更していない。

## Git・最終確認

変更対象はこの記録3件に限定した。`git diff --check`、staging対象、製品/test/config/data blob不変、branch、remote alignment、clean statusをcommit/push前後に確認する。GitHub workflowは開始SHAでtracked filesがなく、Local08 branchもpush前に存在しないことを確認した。push後の実SHAとworkflow起動の有無は最終報告に記録する。

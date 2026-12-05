# Cloud対応完了判定（Batch 17時点）

対象はBatch1–16の記録とBatch17での限定レビュー指摘R01〜R08修正・最終Cloud検証。全体静的監査は再実施せず、変更箇所と呼出影響だけを再確認。詳細は[`batch-17.md`](batch-17.md)、[`coverage-batch-17.md`](coverage-batch-17.md)、[`apk-artifact-license-batch-17.md`](apk-artifact-license-batch-17.md)。

| 区分 | 残件・根拠 | 次の受入条件 |
|---|---|---|
| (1) Cloudで重要 | Batch17の最終ソース/test SHA `fe69c3fc90e510a39152ef7bc4becf4c113e59a7`をclean worktreeで検証。C# 431/431、skip0、Python 26/26、revision11 Python/C# validator成功、analyzer/vulnerability scan成功。clean Debug/Release publishはwarning0/error0、APK assembly-storeまで対応確認 | Cloud内で実施可能なBatch17ゲート完了。証拠は[`batch-17.md`](batch-17.md)と[`apk-artifact-license-batch-17.md`](apk-artifact-license-batch-17.md)。実機検証は別途 |
| (2) 低優先 | Batch15で安全なbackup/replace経路を追加したため限定性能確認を記録。中央値1.769ms→2.901ms、15標本中最大15.573ms。詳細は[`performance-batch-15.md`](performance-batch-15.md) | まれなseed更新の約248KiB fixtureであり最適化目標ではない。端末応答・起動・ピークRAMは実機測定 |
| (2) 低優先 | Batch17 coverage Infrastructure 62.7%、合算70.0%。参考目安を追う目的の作業は行わず、全suiteは最終製品/test SHAで成功 | 新たな具体的な高影響未検証分岐が見つかった場合だけ評価 |
| (2) 低優先 | Batch13/14の全依存artifact SBOMでruntime native 6件、DEX/assembly store内の全依存assemblyの厳密帰属に未解決範囲あり。Batch16ではBatch15由来のInfrastructure assembly収録だけを確認し、全依存SBOMは再作成していない | 新たな正式mapping metadataが得られた場合に対象範囲を限定して追補。完全SBOMをCloud終了条件にしない |
| (2) 低優先 | peak memory/GC計測、軽微なstatic audit。`dotnet-trace`がなく対象計測なし。coverage/security/build/validatorは実行済み | 計測手段提供または具体的保守問題がある場合に限定 |
| (3) Cloud制約 | Android Emulator/Appium/`dotnet-trace`なし、`/dev/kvm`なし、ADB deviceなし。root権限はOS file delete-deniedの自然再現に不向き | 計測/実行可能な環境またはpermission-aware filesystem提供後に補う |
| (4) 実機/ローカル必須 | API24端末、代表OS/画面サイズ/font scale/TalkBack、起動・frame・scroll・peak memory、UI応答、background/resume、backup/restore | `local-codex-handover.md`の手順・受入条件で証拠を保存 |
| (4) 実機/ローカル必須 | 旧versionからの更新と実端末SQLite/cache移行・復元 | 旧版から更新し日程/観戦予定/seat/note/favorite/cacheを検査。失敗後rollbackも確認 |
| (5) ユーザー/法務/署名 | チーム画像/ロゴの権利、ストア配布許諾、正式release署名鍵/証明書 | 権利者/ユーザーが確認。秘密鍵はGit外で管理し署名済み最終APKを再監査 |
| (6) ChatGPT選手データ | revision11 candidateはPython/C#構造検証済みだが正式事実確定・選手データ正式反映は別担当 | 出典/区分未解決事項をChatGPTが確認し、明示承認後にplayer-data管理手順へ反映 |

Batch17では初回Release publishが診断なしexit 1となった後、single-node detailed clean publishが成功し0 warning/0 errorだった。C#全suite、Python validator、revision11候補、解析、脆弱性確認、Debug/Release、APK署名/manifest/notice/収録assemblyを完了した。Cloud内で指示された重要作業は完了と判断する。API24実機、画面/検索navigation race、電源断/OS kill、active reader/WAL、Android backup/restore、正式署名/権利は未確認。Cloud完了はrelease準備完了・main統合許可を意味しない。ローカルCodex移行は開始していない。

## Batch 20追記（2026-12-05）

Batch20でC18〜C21のCloud対応と限定最終ゲートを実施した。結果は[`batch-20.md`](batch-20.md)、C# coverageは[`coverage-batch-20.md`](coverage-batch-20.md)、最終APK/構成/assembly系譜は[`apk-artifact-license-batch-20.md`](apk-artifact-license-batch-20.md)。

- C# 464 passed / 0 failed / 0 skipped、Core+Infrastructure 85.4% lines / 70.1% branches。Python 29/29成功。revision 11候補v2検証、analyzer、app/Core/Infrastructure/Core.TestsのNuGet vulnerability scan、clean Debug、single-node Release APK publishは成功。既存v1 catalog validatorの代表歴出典不足2件は継続。
- Cloud内で可能な指定作業に未完了はない。Android実機へのinstall/update、navigation/TalkBack、API24互換の実動作、WAL/active reader/電源断、backup/restore、正式署名・配布権利はCloudで証明できない。`local-codex-handover.md`に受入手順を更新。
- Batch20完了は実機受入完了、正式release、main merge、ローカルCodex移行の開始許可を意味しない。後続作業は新しいユーザー指示を待つ。

## Batch 19追記（2026-12-05）

Batch19の修正・検証記録は[`batch-19.md`](batch-19.md)。C01–C17を確認し、独立レビューで追加されたReplacement/Otherカテゴリの観戦予定一意性問題も修正した。Cloud全C# suiteは448/448・skip0、Python suiteは29/29成功。revision11候補v2 validator、analyzer、4 projectの脆弱性検査に問題なし。clean Debug/Release APKのhash、署名、manifest、notice、assembly-store系譜は[`apk-artifact-license-batch-19.md`](apk-artifact-license-batch-19.md)に記録する。実機画面操作、TalkBack、backup/restore、正式署名・権利確認は残件で、Cloud完了はrelease承認やmain統合許可を意味しない。

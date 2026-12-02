# Cloud対応完了判定（Batch 15時点）

対象はBatch1–14の記録、Batch14開始SHAでの現状、今回の限定異常系・DB置換保全確認。既往のコードレビュー結果は各Batch記録とBatch10 review ledgerを再利用し、全面再レビューは繰り返していない。詳細は[`batch-15.md`](batch-15.md)、[`coverage-batch-15.md`](coverage-batch-15.md)、[`performance-batch-15.md`](performance-batch-15.md)。

| 区分 | 残件・根拠 | 次の受入条件 |
|---|---|---|
| (1) Cloudで重要 | Batch15でLeagueOneDatabaseのinvalid seed、途中backup copy、置換+復旧連続失敗、新instance復旧、version更新を隔離SQLite fixtureで検査。Schedule snapshot不正値とteam fetch redirect/cache経路も固定fixtureで確認。再開環境には.NET SDKがなく最終assertion後の再実行はできていない | 修正・証拠は[`batch-15.md`](batch-15.md)と[`coverage-batch-15.md`](coverage-batch-15.md)。実行環境復旧後はDB系対象テストを再実行する |
| (1) Cloudで重要 | Batch15で安全なbackup/replace経路を追加したため限定性能確認を記録。中央値1.769ms→2.901ms、15標本中最大15.573ms。詳細は[`performance-batch-15.md`](performance-batch-15.md) | rare seed updateの約248KiB fixtureであり最適化目標ではない。端末応答・起動・ピークRAMは実機測定 |
| (1) Cloudで重要 | Batch15 coverageはInfrastructure 61.9%、合算69.7%。参考目安未達を理由とした対象拡大はしない。最終assertion追加後の全suite再実行はSDK不在で未確認 | `coverage-batch-15.md`に成功済みrunと未再実行範囲を明記。環境復旧時は限定テストから実行 |
| (1) Cloudで重要 | APK runtime 6件、DEX2件、assembly store内部assemblyの厳密対応なし。Batch14 APK hashはBatch13同一、既存34対象CSVを再利用。6件の同名/hash source searchでも一致なし | SDK pack/MSBuild assets/intermediate/artifact hashesと利用可能ツールの証拠はBatch13/14 license record。正式な追加mapping metadataがない限りfamily-levelのまま |
| (2) 低優先 | peak memory/GC計測、軽微なstatic audit。`dotnet-trace`がなく対象計測なし。coverage/security/build/validatorは実行済み | 計測手段提供または具体的保守問題がある場合に限定 |
| (3) Cloud制約 | Android Emulator/Appium/`dotnet-trace`なし、`/dev/kvm`なし、ADB deviceなし。root権限はOS file delete-deniedの自然再現に不向き | 計測/実行可能な環境またはpermission-aware filesystem提供後に補う |
| (4) 実機/ローカル必須 | API24端末、代表OS/画面サイズ/font scale/TalkBack、起動・frame・scroll・peak memory、UI応答、background/resume、backup/restore | `local-codex-handover.md`の手順・受入条件で証拠を保存 |
| (4) 実機/ローカル必須 | 旧versionからの更新と実端末SQLite/cache移行・復元 | 旧版から更新し日程/観戦予定/seat/note/favorite/cacheを検査。失敗後rollbackも確認 |
| (5) ユーザー/法務/署名 | チーム画像/ロゴの権利、ストア配布許諾、正式release署名鍵/証明書 | 権利者/ユーザーが確認。秘密鍵はGit外で管理し署名済み最終APKを再監査 |
| (6) ChatGPT選手データ | revision11 candidateはPython/C#構造検証済みだが正式事実確定・選手データ正式反映は別担当 | 出典/区分未解決事項をChatGPTが確認し、明示承認後にplayer-data管理手順へ反映 |

Batch15でCloud上のDB置換時保全と複数の固定fixture異常系を実施した。再現可能な高優先Cloud異常系に未修正のデータ消失問題は確認されていない。最終DB assertion後に.NET SDKがないため、その最終差分の再実行は残る。APK hash/sizeは記録上Batch14と同一だが、今回の実行環境から成果物内容を十分再検査できていない。API24実機、電源断/OS kill、active reader、backup/restore、TalkBack/画面、正式署名/権利は未確認であり、Cloud終了はrelease準備完了・main統合許可を意味しない。ローカルCodex移行は開始していない。

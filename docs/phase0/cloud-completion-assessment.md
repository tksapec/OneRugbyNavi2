# Cloud対応完了判定（Batch 16時点）

対象はBatch1–15の記録、Batch15最終SHAの再検証とAPK由来確認。Batch16は最終検証専用で、ソース変更なし。既往のコードレビュー結果は各Batch記録とBatch10 review ledgerを再利用し、全面再レビューは繰り返していない。詳細は[`batch-15.md`](batch-15.md)、[`batch-16.md`](batch-16.md)、[`coverage-batch-16.md`](coverage-batch-16.md)、[`apk-artifact-license-batch-16.md`](apk-artifact-license-batch-16.md)。

| 区分 | 残件・根拠 | 次の受入条件 |
|---|---|---|
| (1) Cloudで重要 | Batch16で固定.NET11環境doctor成功。Batch15最終source/test SHAの全suite 422/422、skip0、clean Debug/Release publish成功。APKに含まれるlinked DLL/assembly storeの対応を確認 | Cloud内の検証ゲート完了。根拠は[`batch-16.md`](batch-16.md)。再現可能な重大Cloud blockerなし |
| (2) 低優先 | Batch15で安全なbackup/replace経路を追加したため限定性能確認を記録。中央値1.769ms→2.901ms、15標本中最大15.573ms。詳細は[`performance-batch-15.md`](performance-batch-15.md) | まれなseed更新の約248KiB fixtureであり最適化目標ではない。端末応答・起動・ピークRAMは実機測定 |
| (2) 低優先 | Batch16 coverage Infrastructure 61.9%、合算69.7%。参考目安未達だが全suiteは最終SHAで成功し、数値自体はCloud blockerでない | 新たな具体的な高影響未検証分岐が見つかった場合だけ評価 |
| (2) 低優先 | Batch13/14の全依存artifact SBOMでruntime native 6件、DEX/assembly store内の全依存assemblyの厳密帰属に未解決範囲あり。Batch16ではBatch15由来のInfrastructure assembly収録だけを確認し、全依存SBOMは再作成していない | 新たな正式mapping metadataが得られた場合に対象範囲を限定して追補。完全SBOMをCloud終了条件にしない |
| (2) 低優先 | peak memory/GC計測、軽微なstatic audit。`dotnet-trace`がなく対象計測なし。coverage/security/build/validatorは実行済み | 計測手段提供または具体的保守問題がある場合に限定 |
| (3) Cloud制約 | Android Emulator/Appium/`dotnet-trace`なし、`/dev/kvm`なし、ADB deviceなし。root権限はOS file delete-deniedの自然再現に不向き | 計測/実行可能な環境またはpermission-aware filesystem提供後に補う |
| (4) 実機/ローカル必須 | API24端末、代表OS/画面サイズ/font scale/TalkBack、起動・frame・scroll・peak memory、UI応答、background/resume、backup/restore | `local-codex-handover.md`の手順・受入条件で証拠を保存 |
| (4) 実機/ローカル必須 | 旧versionからの更新と実端末SQLite/cache移行・復元 | 旧版から更新し日程/観戦予定/seat/note/favorite/cacheを検査。失敗後rollbackも確認 |
| (5) ユーザー/法務/署名 | チーム画像/ロゴの権利、ストア配布許諾、正式release署名鍵/証明書 | 権利者/ユーザーが確認。秘密鍵はGit外で管理し署名済み最終APKを再監査 |
| (6) ChatGPT選手データ | revision11 candidateはPython/C#構造検証済みだが正式事実確定・選手データ正式反映は別担当 | 出典/区分未解決事項をChatGPTが確認し、明示承認後にplayer-data管理手順へ反映 |

Batch16で最終C#ソース/test、Python validator、Android clean Debug/Release、NuGet scansとAPK収録経路を確認した。Cloudで指示された検証作業は完了と判断する。以前同じだったAPK hashはソース変更時刻より前の古いpublish artifactを対象にしていたためであり、clean publishのAPK SHA/sizeは新しい値となった。API24実機、電源断/OS kill、active reader/WAL、backup/restore、TalkBack/画面、正式署名/権利は未確認であり、Cloud完了はrelease準備完了・main統合許可を意味しない。ローカルCodex移行は開始していない。

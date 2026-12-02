# Cloud対応完了判定（Batch 13時点）

対象はBatch1–12の記録、Batch12開始SHAでの現状、今回の変更・検証。既往のコードレビュー結果は各Batch記録とBatch10 review ledgerを再利用し、全面再レビューは繰り返していない。

| 区分 | 残件・根拠 | 次の受入条件 |
|---|---|---|
| (1) Cloudで重要 | v2 one-shard/oversized allocation 30%削減目標未達（今回約7%）。envelope load/validate/serializeと全shard parseが残る | 固定revision/入力で全候補整合性・cache保護を保ち、同一SDK/handlerでp50/p95とallocationを前後比較。30%未達でも理由を定量報告 |
| (1) Cloudで重要 | Infrastructure branch coverage 61.4%、目安70%未達。異常系優先候補はcoverage-batch-13.md参照 | timeout/rollback/キャッシュ破損後のデータ保持・再試行・復旧をテスト |
| (1) Cloudで重要 | APK収録のnative runtime 6件、DEX2件、assembly storeの完全対応が未確立。Batch13 CSVは34対象を証跡付きで部分対応 | SDK/runtime pack/ビルド中間生成物/SBOM公式ツールからartifact単位で追跡。無理な推定をしない |
| (2) 低優先 | 小さな計測差の追跡、残存形式の軽微な静的解析。効果が確認できる場合のみ実施 | 代表的実測差または具体的保守性問題があること |
| (3) Cloud制約 | Android Emulator/Appium/dotnet-traceが見つからず、`/dev/kvm`なし、ADB接続deviceなし | 実行可能な環境/計測器が提供された後、画面・性能試験 |
| (4) 実機/ローカル必須 | Android API24端末、代表OS複数、実画面サイズ/フォント倍率/TalkBack、起動・frame・scroll・GC、UI応答、background/resume、backup/restore | `local-codex-handover.md`の操作と証拠を保存し、重大な欠落・例外なしを確認 |
| (4) 実機/ローカル必須 | 旧versionからの更新と実端末SQLite/data移行 | Batch12 APK等の旧版から更新し、日程/観戦予定/cache保持とrollbackを確認 |
| (5) ユーザー/法務/署名 | チーム画像/ロゴの権利、ストア配布許諾、正式release署名鍵/証明書 | 権利者/ユーザーが確認。秘密鍵はGit外で管理し署名済み最終APKを再監査 |
| (6) ChatGPT選手データ | revision11 candidateはPython/C#構造検証済みだが正式事実確定・選手データ正式反映は別担当 | 出典/区分未解決事項をChatGPTが確認し、明示承認後にplayer-data管理手順へ反映 |

Batch13でCloud上の実行可能な単体/validator/coverage/build/vulnerability/APK静的確認/性能測定を実施した。実機UIと最終配布可否は未確認であり、Cloud作業完了をリリース準備完了・main統合許可とは扱わない。ローカルCodex移行は開始しない。

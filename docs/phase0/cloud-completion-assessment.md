# Cloud対応完了判定（Batch 14時点）

対象はBatch1–13の記録、Batch13開始SHAでの現状、今回の異常系・性能・APK再確認。既往のコードレビュー結果は各Batch記録とBatch10 review ledgerを再利用し、全面再レビューは繰り返していない。詳細は[`batch-14.md`](batch-14.md)と[`coverage-batch-14.md`](coverage-batch-14.md)。

| 区分 | 残件・根拠 | 次の受入条件 |
|---|---|---|
| (1) Cloudで重要 | Batch14でseed破損時の既存DB保全/retryとshard eviction失敗後のgeneration保全/retryを実証。残るLeagueOneDatabase replacement rename/backup rollback failure、SQLite任意破損値、TeamCatalogParser不正URI/redirectは直接再現未了 | 可制御filesystem/SQLite fixtureと固定HTMLで保全状態まで検証。今回確認したものは[`coverage-batch-14.md`](coverage-batch-14.md) |
| (1) Cloudで重要 | one-shard/oversized 30% allocation削減目標未達。Batch14 same-source repeatではone-shard +5.0%、all/oversizedはほぼ同値。全shard parseとenvelope load/validate/serializeが残る | 性能処理に変更根拠なし。今後変更するなら固定input、同SDK/handler、保存旧世代/validator全件を含め前後比較。30%未達は定量記録済み |
| (1) Cloudで重要 | Infrastructure branch coverage 61.5%、目安70%未達（Batch13 61.4%）。合算は69.5%で変化なし。数値のみを上げず、残る高影響branchをcoverage-Batch14表で列挙 | 置換rollback/破損field/invalid source URI等の再現方法を整備してから必要箇所を検証 |
| (1) Cloudで重要 | APK runtime 6件、DEX2件、assembly store内部assemblyの厳密対応なし。Batch14 APK hashはBatch13同一、既存34対象CSVを再利用。6件の同名/hash source searchでも一致なし | SDK pack/MSBuild assets/intermediate/artifact hashesと利用可能ツールの証拠はBatch13/14 license record。正式な追加mapping metadataがない限りfamily-levelのまま |
| (2) 低優先 | peak memory/GC計測、軽微なstatic audit。`dotnet-trace`がなく対象計測なし。coverage/security/build/validatorは実行済み | 計測手段提供または具体的保守問題がある場合に限定 |
| (3) Cloud制約 | Android Emulator/Appium/`dotnet-trace`なし、`/dev/kvm`なし、ADB deviceなし。root権限はOS file delete-deniedの自然再現に不向き | 計測/実行可能な環境またはpermission-aware filesystem提供後に補う |
| (4) 実機/ローカル必須 | API24端末、代表OS/画面サイズ/font scale/TalkBack、起動・frame・scroll・peak memory、UI応答、background/resume、backup/restore | `local-codex-handover.md`の手順・受入条件で証拠を保存 |
| (4) 実機/ローカル必須 | 旧versionからの更新と実端末SQLite/cache移行・復元 | 旧版から更新し日程/観戦予定/seat/note/favorite/cacheを検査。失敗後rollbackも確認 |
| (5) ユーザー/法務/署名 | チーム画像/ロゴの権利、ストア配布許諾、正式release署名鍵/証明書 | 権利者/ユーザーが確認。秘密鍵はGit外で管理し署名済み最終APKを再監査 |
| (6) ChatGPT選手データ | revision11 candidateはPython/C#構造検証済みだが正式事実確定・選手データ正式反映は別担当 | 出典/区分未解決事項をChatGPTが確認し、明示承認後にplayer-data管理手順へ反映 |

Batch14でCloud上の重要なデータ保全/異常系、C# full coverage、Python/C# revision11 validators、Debug/Release、NuGet vulnerability、APK静的検査を実施した。実機UI/restore・正式配布可否は未確認であり、Cloud作業完了をrelease準備完了・main統合許可とは扱わない。ローカルCodex移行は開始していない。

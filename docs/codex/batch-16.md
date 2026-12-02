# OneRugbyNavi2 統合バッチ16 — 最終コミット検証とAPK由来確認（Cloud終了ゲート）

2026-12-02
開始: codex-work/batch-15 / 6df50195751846a30ce1730723ab238071b88bd5
保存: codex-work/batch-16
main基準: ef71554180084bbbecc5575c14581e7a434b8f1c
選手データ候補（読取専用）: 55949e0b6ac47d35fecfc2286908eed0f1d4d57c (revision 11)

## 0. 目的と作業範囲
Batch15の実装成果は承認済みだがCloud最終検証は未承認。最後のassertion変更後にSDK不在で未再実行、さらにLeagueOneDatabase.csに179行分の差分があるのにBatch15記録のRelease APK SHA-256/sizeがBatch14と同一であり、最終ソースの反映を確認できていない。この2点を解消する検証専用Batchとする。新機能、性能最適化、coverage数値追求、完全SBOM追求、UI刷新、依存更新、選手事実の編集は行わない。テスト/ビルドで実際の不具合が確認された場合のみ再現・原因に基づく最小修正を認める。重要な設計変更が必要なら根拠と選択肢を報告して停止。
開始前status/HEAD/branch/origin、AGENTS.md、ユーザー指示を確認。既存変更を破棄しない。docs/phase0/batch-15.md、coverage-batch-15.md、performance-batch-15.md、cloud-completion-assessment.md、local-codex-handover.md、current-specification.md、apk-artifact-license-batch-14.md、tools/cloud/README.md、global.jsonを参照。
原則GPT-6 Luna・軽。必要時のみ同一モデル内で推論強度を上げる。上位モデルへの変更は明示許可、GPT-6.1 Terraを超えるモデルはユーザー明示指定時のみ。サブエージェント原則なし。モデル/推論強度を確認不能なら明示。既往の結果を再利用し、最終状態で必要な検証のみ実施。

## A. Cloud環境復旧
最初に tools/cloud/env-maui11.sh を読み、既存SDK/workload/JDK/Android SDKの有無を調べて環境を有効化する。tools/cloud/doctor-maui11.shで確認。存在しない場合は tools/cloud/README.md の固定バージョンの手順に従い、tools/cloud/setup-maui11.shでGit管理外のtooling rootへ復旧を試みる。SDK11.0.100、workload set11.0.100.1、MAUI Android workload11.0.0、Android API37、Build Tools37.0.0、JDK17を維持し、勝手な代替SDK/依存更新を行わない。実環境・コマンド・結果を記録する。
認証情報の開示、証明書検証無効化、ライセンス自動承諾、無断sudoは禁止。ネットワーク/ライセンス/容量/環境設定による復旧不能時は具体的エラーと必要な環境設定を報告し、同じ失敗を無制限に反復しない。SDKが得られない場合は未実施を明示し、Cloud完了承認を要求しない。既存環境を破壊せず、未追跡/ユーザー作業を削除しない。

## B. 最終SHAの対象テストと回帰検証
開始SHAそのもの（または正当な最小修正後の最終製品/テストソース）を検証する。Batch15以前のテストログを最終状態の成功扱いにしない。
- LeagueOneDatabaseConcurrencyTestsを優先。最終assertion（invalid seed例外とinner exception、失敗時marker保持、pooled readerのjournal_mode/version、WAL/SHM不存在等）を含むソースで全対象ケースを実行。backup作成失敗/置換失敗/復元失敗/次instance復旧/複数version/初回破損seedを確認。DBの用途と別DB非変更の境界を維持。backupのバイト一致とSQLite可読性は別。古い破損DBのbackup、欠落version設定、復元時の選択、active reader/WALの限界をBatch15コードレビューの範囲で確認するが、Android固有挙動や電源断の保証をCloud結果から断定しない。明確な不具合がない限り追加機能や広範なテストは不要。
- 失敗時にassertionを緩めたりskipして成功扱いしない。意図した契約、fixtureと実装を調べ、必要最小限の修正・回帰。正当な修正でテスト件数が変化した場合は理由を記録。
- revision11候補を一時ディレクトリから入力し、全C# coverage runを1回実施（coverage-maui11.sh、最終ソースをビルドすること）。全C#実行とcoverage実行の不要な重複を避ける。Batch15参考値422成功、失敗/skip0、Core93.0/78.1%、Infrastructure79.2/61.9%、合算84.6/69.7%（line/branch）。coverage未達自体はblockerにしない。
- Python全件（参考26+7 subtests）、revision11 Python/C# validator、変更範囲のコードレビュー・analyzer、NuGet直接/間接脆弱性監査を最終環境で確認。候補データは検証入力のみで製品へコピーしない。

## C. クリーンビルド・APKソース反映（必須）
Batch14/15記録上のAPK: 32,588,202 bytes、SHA-256 ae4e519b2b930cad8da94be60da995988864414f60d90a17254a9b94e08178cd。Batch15製品ソースの実変更に対して同一である理由を確認する。断定せず、古い成果物、出力先の誤認、incremental build、ProjectReference/compile inputs、trimming/packaging等を順に切り分ける。
- 検証するHEADとソースハッシュを記録。隔離した新規worktree/ビルドディレクトリ等を利用して、過去のbin/obj/publish/APKを再利用しないクリーンrestore、Debug build、Release publishを実行。既存ユーザー作業や未追跡ファイルをgit clean等で削除しない。
- OneRugbyNavi2.csprojのInfrastructure ProjectReference、実際のコンパイル対象LeagueOneDatabase.cs、生成Infrastructure DLL、Release trimming/assembly store、APK出力先を追跡。publishの直後に実際の生成物を特定し、versioned copyとSigned APKの対応を確認。ビルドログ、必要なMSBuild項目、DLL/packaging intermediate/収録物hash、利用可能なIL/assembly store解析から新しいReplaceDatabase/RestoreDatabaseFromBackupIfMissing等の実装が収録される根拠を示す。単にAPK hashが変化しただけ、タイムスタンプが新しいだけで反映済みとしない。trimmed assemblyのため名前が確認できない場合は実際のpackaging入力との対応等の代替証拠と限界を記録。無関係な完全SBOM調査に拡大しない。
- APK SHA-256、size、application ID、min/target API、ABI、permissions、署名証明書/検証、LICENSES/NOTICE（Batch13追加MIT含む）を新成果物で再確認。旧APK記録と比較。収録依存の変更範囲をBatch13/14の証拠と照合。APKはCloud Debug署名で配布用ではない。
- app ID com.tksapec.onerugbynavi2、.NET11/MAUI11、min API24、target API37、arm64-v8a/x86_64、既存バージョン/署名設定、データ互換性・配信URL・backup除外・権限を維持。正式鍵を使わない。APKをGitや外部へ送信しない。
最終製品/テストコードを変更した場合、変更後の対象テスト・全suite・関連buildを再実行し、最終状態と記録を一致させる。ドキュメントのみの追記後はソース・設定が不変であることをdiffで証明し、テストの不要な再実行はしない。

## D. Cloud完了判定と記録
docs/phase0/batch-16.mdを作成。環境復旧結果、検証SHA/ソース差分、対象/全テスト結果、coverage、build/APK生成経路・旧記録との不整合の原因/解消状況、APK検査、未確認を記録。必要に応じcoverage-batch-16.md、apk-artifact-license-batch-16.mdを追加し、cloud-completion-assessment.md、local-codex-handover.md、current-specification.mdを更新。過去のBatch15未検証記録は履歴として保持し、今回の検証結果で補う。
Cloud終了条件: 最終製品/テスト状態の全テスト成功、クリーンDebug/Release成功、APKへの製品差分反映の追跡可能な証拠、重大な未解決Cloud不具合なし。失敗や証拠不足は隠さず保留理由を記載。カバレッジ・割当量の参考目標未達、完全SBOMの未同定範囲だけを理由とした追加Batchは不要。Android実機/API24/画面/TalkBack/性能/旧版更新/backup/restore/OS kill/WAL/電源断、正式署名・配布権利・画像ロゴ許諾、ChatGPT担当の選手事実/正式反映は引継ぎ事項として維持。Cloud終了はリリース承認ではない。ローカルへの移行はChatGPT/ユーザーの判定後とする。

## E. Gitと報告
本指示をユーザーが渡した場合、開始SHAを祖先とするcodex-work/batch-16への通常commit/pushのみ許可。同名branchがあれば履歴保護。main、過去branch、codex-instructions、選手データbranch変更、force push、merge、PR、release、GitHub Actions起動、APK外部送信禁止。workflow等でpushがActions起動を招く場合は保留し報告。秘密/鍵/個人データ/APK/候補player-data/巨大ログはcommitしない。diff check/staged check、最終ソースと検証時点の一致、push後remote SHA、main/選手データbranch不変、cleanを確認。
日本語で環境、最終テスト、APK不整合の原因と反映証拠、修正有無、検証結果、Cloud終了可否、残件、commit SHA/push、モデル設定確認可否を報告して停止。追加Batch・ローカル移行・main統合を独断で行わない。

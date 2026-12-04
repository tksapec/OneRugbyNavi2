# Android実機確認 引継ぎ案（Batch 17、ローカル移行前）

この文書は今後の受入試験案。ローカルCodex移行の決定、実機作業、配布を承認するものではない。Batch17でレビュー指摘R01〜R08を修正し、Cloudで全suite、Debug/Release、APK反映を検証した。ローカル移行やAndroid端末試験は開始していない。Cloud結果は実機upgrade/backup/restore受入の代替ではない。Batch17の証跡は[`batch-17.md`](batch-17.md)と関連記録を参照する。

## 端末・証跡

- 最低API: Android 7.0 / API 24。加えて現行の代表Android端末2世代程度。端末モデル、OS/API、画面dp、密度、font scale、APK SHA、開始/終了時刻を記録。
- Debug APKは検証にのみ使う。正式署名/配布確認はユーザー承認と正式鍵が揃った別工程。
- 画面録画/スクリーンショット、Logcat、アプリ起動/終了、計測手順、異常時の再現手順を端末個人情報なしで保存。

## 操作と受入項目

1. 初回起動、日程、試合詳細、チーム一覧、選手検索、絞込み、選手詳細、お気に入り、ランキング、メニューの各画面を開閉。連続タップ/戻る/下部navigation/スワイプ後に画面ずれ・例外・状態消失がない。
2. 小画面と大画面、横幅の異なる端末、font scale 1.0/1.3/1.5で切替。文字切れ、重なり、横はみ出し、主要ボタンの押下不能がない。
3. TalkBackでnavigation、検索filter、試合状態/得点、更新/エラー、favorite状態を読み上げ・操作。タップターゲットとフォーカス順序に重大欠落がない。
4. 初回online同期、同期中の画面操作、同一データno-change、更新失敗後の古いデータ保持、オフライン起動、復帰後再試行を実施。操作が同期待ちで固まらず、状態/最終更新時刻を判別できる。
5. foregroundからbackground、画面ロック、プロセス再生成、network切断/復帰。競合更新、重複要求、DB破損の通知がない。
6. 起動時間（冷/温）、日程画面表示、選手検索応答、リストscroll中のframe/jank、peak memory/GC、同期中UI thread応答を複数回測定し端末条件とともに保存。単一値で合否を決めず、同端末比較を併記。
7. 旧APKから更新し、SQLite schema移行、観戦予定seat/note、favorite、season/cacheを確認。アプリbackup/restoreでユーザー予定の意図したbackup除外が守られ、更新失敗時に既存DBが壊れない。
8. Debug/検証APKで問題がなければ、正式署名鍵の管理者が別途Release署名。APK SHA、署名証明書、min/target API、ABI、permissions、LICENSES、配布権利を最終APKで再確認。

## Cloudで確認済みの保全契約

- ファイルの役割: `leagueone.db`は同梱公式日程seed由来の参照DB。`schedule-user-v1.db`は日程cacheと観戦予定がテーブル分離されて同居するDB。cache削除は日程テーブルだけに限定し、予定を含むDB全体の削除・復元はしない。バックアップ除外設定は維持されている。実端末のOSバックアップ/復元は未確認。

- Batch16で最終SHA `6df50195751846a30ce1730723ab238071b88bd5`を検証。C# 422件成功/skip0、clean Debug buildとRelease publish成功。APKのID/API/ABI/権限/署名/noticeを確認し、linked Infrastructure DLLとAPK assembly-store manifestにBatch15置換処理が含まれることを確認した。APK SHA/sizeは`54b71220cfcf24f86b91adf268b05939233e8ec73238111f45d6861e770b6cbb` / 31,908,132 bytes。Cloud Debug署名の検証用artifactである。

- Batch15 `Backup_copy_failure_keeps_old_database_and_retryable_seed`, `Failed_replace_and_restore_keep_valid_backup_for_new_instance_recovery`, `Newer_seed_replacements_keep_distinct_valid_backups`: seed置換のbackup/restore保全、probe/version/hashとcache marker、複数世代backupを確認。active reader、電源断、Android固有filesystemは別途実機確認。
- Batch15 `Malformed_snapshot_count_is_classified_without_erasing_snapshot_or_attendance_data`: malformed snapshotで旧payload/時刻、seat/noteを残し、通常fetch retryできる。

- Batch14 `Invalid_replacement_seed_preserves_user_data_and_allows_safe_retry`: 破損seed読込失敗後に既存DBのSHA-256とprobe rowを失わず、有効seedでretry可能。
- Batch14 `Failed_shard_cache_eviction_preserves_active_generation_and_retry_recovers`: 容量確保のdelete failureで旧player generationを維持し、削除可能な再試行で容量を回復して次世代へ切替。
- `ScheduleSqliteRepositoryTests` transaction rollback/migration/attendance seat-note test: Cloudのisolated SQLite fileで確認済み。端末固有filesystem/WAL/backup挙動は実機で再確認。

## Batch 19追記（2026-12-05）

CloudでのBatch19記録: [`batch-19.md`](batch-19.md)、coverage: [`coverage-batch-19.md`](coverage-batch-19.md)、APK/notice: [`apk-artifact-license-batch-19.md`](apk-artifact-license-batch-19.md)。検証用Release APK SHA-256は`59fbb307eccb1e4d68f10962b0457882ac46bf5a34dd84d8ec3eba97ddba4f6d`。revision 11候補は一時領域の読取専用検証入力として使用し、player-data branchや同梱データは変更していない。v1 catalog validatorの代表歴source attribution 2件は開始SHAのvalidator/データでも再現したため、事実データ担当のレビュー事項として残す。

実機受入はまだ開始しない。別途指示を受けるまでAPK install、既存アプリ更新、端末データ操作、ローカル移行は行わない。実機工程で参照する最終APK hashと署名・構成はartifact記録を確認する。

## 判定

画面の主要操作・通信失敗・offline・復帰・font scale・TalkBack・SQLiteのデータ保持でblocker/critical不具合がなく、ログと証跡が揃うこと。Cloudで実施済みのvalidator、automated tests、Debug/Release build、APK static checksは実機受入れの代替にしない。

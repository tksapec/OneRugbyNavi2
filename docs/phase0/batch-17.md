# 統合Batch 17 — 独立レビュー指摘 R01〜R08

- 指示書: `codex-instructions:docs/codex/batch-17.md`、branch SHA `72335fe19a56ba67e8527014f668dc4f5e735e98`、blob SHA `e3db805b8243e9a9a05edc1b8718bdb5c340a1dd`。参照専用。mergeなし。
- 開始: `codex-work/batch-16` / `ab5bfcfc1de65a8d58591ac48c6eb92997610524`。作業: `codex-work/batch-17`。
- 製品・テストの最終ソースSHA: `fe69c3fc90e510a39152ef7bc4becf4c113e59a7`。APKはこのSHAを祖先とする同一ソースからclean worktreeで生成。
- 変更はレビュー指摘に限定。依存構成、ターゲットAPI、データ内容、選手データ、正式署名、画面機能の追加・削除はなし。

## R01 — 未検証URLを画像ローダへ直接渡す経路（修正）

`TeamCard.LogoSource`からHTTPS `UriImageSource`へのfallbackを除去。表示元は検証済みキャッシュ、同梱画像、イニシャルbadgeの順。`TeamListPage`の取得経路は既存の`ImageAssetCache`を使用し、host allowlist、redirect拒否、8 MiB上限、画像signature/dimensions検証、最大4並列、12秒HTTP期限と15秒画面処理期限を維持する。期限切れ/取消時は検証済みcache fallbackのみを表示する。対象ファイルと呼出元を検索し、別の`UriImageSource`使用がないことを確認。`TeamLogoSourceUrlTests`の正規host/外部host/HTTP/port/credentials判定と画像signature/boundsテストは全件suiteで通過。画像実通信・実機描画は未確認。

## R02 — player envelope書込み上限（修正）

`ActivateEnvelopeAsync`の先頭で最終JSON UTF-8 byte配列長を読込上限32 MiBと照合し、超過時は`.next`作成、previous世代置換、active切替、marker書込みの前に拒否する。通常世代更新と同revisionの旧形式hash補完は同じactivation経路を通る。境界試験は32 MiB同値を許可し、+1 byteを拒否。`Oversized_envelope_activation_preserves_current_previous_marker_and_allows_retry`は旧active/previous/markerの不変と次revisionへのretryを実際のactivation経路で確認。escape/日本語を含むJSONのUTF-8測定試験も追加。上限値は変更していない。

## R03 — 座席・個人メモの原子的更新（修正）

`UpdateAttendancePlanDetailsAsync`を追加し、長さ、key、UTC offsetをDB操作前に検証後、seat/note/`updated_at_utc`を一つのparameterized `UPDATE`で保存する。値が空ならNULLに正規化し、key不存在は失敗。ページ編集は単一APIを呼ぶ。既存のseat/note単独APIは維持。`Attendance_plan_details_update_is_atomic_validated_and_preserves_other_fields`は成功、長さ/UTC/key異常、SQL triggerによるDB失敗、再読込、attended/season-ticket/added-at/試合情報の維持と失敗後の値不変を隔離DBで確認。

## R04 — 日程refresh世代競合（修正・画面受入は残件）

要求seasonを開始時に固定し、fetch結果のseason key/labelで成功snapshotを保存する。fallback側もseason key/labelをローカルに固定。保存失敗catchと外側の失敗経路に世代照合を追加し、古い成功/失敗/取消が現在画面のmessage・warning・list/filter/loadingを更新しないようにした。`CancellationToken`を`ScheduleCacheStore.SaveAsync`からSQLite repositoryへ渡し、transaction内の行処理前とcommit直前に取消を確認する。DB commit済みの場合はcommit成功データをrollbackしたとは扱わず、世代guardで画面反映だけを抑える。`Cancelled_old_schedule_write_cannot_replace_a_newer_committed_snapshot`で既存snapshot保持を確認。MAUI画面を含む遅延UI harnessはなく、実画面のシーズン切替・保存失敗/取消競合は実機受入に残す。

## R05 — 選手検索のcancel後復帰（修正・画面受入は残件）

新検索が成功するまで既存一覧を消さず、取消/旧generationでは一覧を書き換えない。画面離脱時に検索をcancelし、復帰時に中断フラグがあれば検索を再実行する。検索例外は未観測のfire-and-forget taskに残さず現画面状態を保つ。画面navigation自動テスト用MAUI harnessはなく、連続検索/離脱復帰の実機操作確認は未実施。

## R06 — leagueone seed/backupの論理検証（修正）

物理`quick_check`に加え、実際に参照する`app_settings`、`asset_files`、`teams`、`divisions`、`matches`の必須table/column、build timestamp、builder version、対応schema version `1`を確認する。schema不備のcurrent DBはseedより新しいかの比較で有効扱いせず、置換可否を通常のbackup/replace経路で決める。復元backupも同じ検証を受ける。`Physically_valid_but_logically_incompatible_seed_is_rejected`はquick_checkが通るtable/column欠落、未知schema、version欠落を拒否しDB未作成を確認。`Invalid_backup_is_not_restored_when_database_file_is_missing`は不正backupを改変/復元せず有効seedを使うことを確認。既存正常DB/backupと置換失敗時の保全は既存suiteおよびBatch15の証拠を再利用。

## R07 — valid backup世代の保持（修正）

正常置換後にcurrent DBの再検証が通った場合だけ、`leagueone.db.backup-*.db`に一致する有効backupの直近2世代を残し、さらに古い有効分だけを整理する。削除はBest effortで、I/O/権限失敗を置換失敗に変えない。invalid backup、復旧中または置換失敗経路のbackupは削除しない。3回のseed置換で直近2世代が読めることを検証し、既存の失敗/復旧テストで失敗中backupを確認。実OSのアクセス拒否条件はCloudで再現していない。

## R08 — SQLite役割の仕様誤記（修正）

`current-specification.md`と実機handoverを、`leagueone.db`（同梱公式日程seed由来の参照DB）と`schedule-user-v1.db`（日程cacheと観戦予定をテーブル分離して同居するDB）に訂正。cache削除はschedule tablesだけ、user DBとsidecarはAndroid backup対象外と記載。過去Batch記録は履歴として変更していない。Android backup rulesは差分なし。実端末OS restoreは未確認。

## 検証・残件

- 固定MAUI11環境 doctor成功。clean worktree `fe69c3f`でC# 431 passed / 0 failed / 0 skipped、coverage付きで実行。Python 26 passed。revision 11候補SHA `55949e0b6ac47d35fecfc2286908eed0f1d4d57c`のPython/C# validatorは2026-27、1,451人、27 team shardで成功。
- `dotnet format analyzers OneRugbyNavi2.sln --verify-no-changes --no-restore`成功。4プロジェクトのNuGet vulnerability scanはvulnerable packageなし。
- clean Debug build: 0 warning / 0 error。clean Release publishは初回に診断のないexit 1があり、clean後のsingle-node detailed buildで成功、0 warning / 0 error。
- APK hash/収録assembly/署名などは[`apk-artifact-license-batch-17.md`](apk-artifact-license-batch-17.md)、coverageは[`coverage-batch-17.md`](coverage-batch-17.md)。APKは確認用debug署名で、repoへ追加していない。
- 残件: 実機UI/TalkBack/navigation race、実端末SQLite WAL/active reader/電源断/OS backup restore、Android版画像実通信、Release正式署名/配布権利。Cloud内で可能な修正・静的検証・build/APK検証は完了。

## Git・AI構成

開始SHAからの通常commitのみ。作業branch以外は更新していない。GitHub Actions/PR/merge/releaseは実行なし。branch pushとremote SHA一致は完了後追記する。実行環境からメインモデル/推論強度を確認できず、GPT-6 Luna/軽を使用したとは断定しない。subagentなし。

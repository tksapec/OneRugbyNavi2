# OneRugbyNavi2 統合バッチ17 — ChatGPT独立レビュー指摘 R01〜R08 の限定修正

2026-12-03
開始: codex-work/batch-16 / ab5bfcfc1de65a8d58591ac48c6eb92997610524
作業・保存: codex-work/batch-17
main基準: ef71554180084bbbecc5575c14581e7a434b8f1c
選手データ候補（読取専用）: player-data-review/2026-12-02 / 55949e0b6ac47d35fecfc2286908eed0f1d4d57c (revision 11)

## 0. 目的・制約
Batch16でCloud最終検証を完了したが、その後ChatGPTが現行ソースを独立静的レビューし、R01〜R08を指摘した。今回だけCloud作業を再開し、8件の根拠確認・必要最小限の修正・回帰検証を行う。未再現の条件付き指摘を確定不具合とみなさず、実際の呼出経路・仕様・既存テストを確認する。指摘が成立しない場合は根拠を示し、不要な修正をしない。優先順はR01〜R04、R05/R06/R08、R07。カバレッジ数値、性能目標、完全SBOM、全面再レビュー、新機能・UI刷新・依存更新・選手事実の編集は対象外。重大な追加問題を見つけた場合は証拠と影響を報告し、範囲外の大変更は独断で行わない。
開始時にAGENTS.md（存在する場合）、ユーザー指示、status/branch/HEAD/remotes、作業ツリーを確認。既存作業を破棄しない。指示書branchは参照専用でmergeしない。docs/phase0/batch-15.md、batch-16.md、coverage-batch-16.md、apk-artifact-license-batch-16.md、cloud-completion-assessment.md、local-codex-handover.md、current-specification.md、tools/cloud/README.md、既存レビュー・テストを参照。既存local-01指示は旧基準SHAのため今回実行しない。
原則GPT-6 Luna・推論強度「軽」。必要時のみ同一モデル内で推論強度を上げる。上位モデルへの変更は明示許可、GPT-6.1 Terraを超えるモデルはユーザー明示指定時のみ。設定を確認できなければその旨を報告。サブエージェント原則なし。利用量を抑制し、必要な検証を省略しない。

## R01 高 — ロゴ画像取得の検証迂回
対象 DataModels.cs TeamCard.LogoSource L16–20、TeamListPage.cs BuildTeamCardsAsync、ImageAssetCache.cs、TeamLogoSourceUrl.cs、TeamLogoResolver.cs。検証済みキャッシュ/同梱画像がない場合、UriImageSourceによりHTTPSのみを条件に直接取得し得る。通常取得のhost allowlist、最大8MiB、画像形式/寸法、同時数・期限等を迂回する可能性がある。上流の2026専用完全性検証だけに依存しない。
- 実際に利用される経路と画像取得の全呼出元を確認し、TeamCardの無検証URL直接取得を廃止。検証済みローカル画像→同梱画像→イニシャルbadge（または既存placeholder）の順に統一する。既存の正当なロゴ表示を維持。未検証URLを別のMAUI画像ローダへ渡さない。
- ダウンロード上限、redirect拒否、期限、画像signature/dimensions、既存cache保持の契約を維持。期限・キャンセル後に直接取得されないことを確認。空/外部host/HTTP/壊れた画像/過大画像/timeout/正当な画像/同梱なしをfixtureまたは既存テストで検証。badge表示条件の整合性を確認する。実機での表示や描画は未実施として引き継ぐ。
- 画像権利の法的判断・同梱資産の削除/置換・外部公開は行わない。

## R02 高 — envelope書込みと読込みのサイズ制約不一致
対象 Infrastructure/OneRugbyNavi2.Infrastructure/PlayerCatalogDistributionService.cs L173–198、L274–301、ActivateEnvelopeAsync。全shard16MiB、envelope読込み上限32MiB等に対し、JSON文字列のescape・再シリアライズ後の最終UTF-8 bytesが読込み上限以内かを保存前に確認していない可能性。
- 通常更新・同revision旧形式hash補完等、すべてのenvelope activation経路を確認。共通の上限チェックを世代切替・previous変更・marker書込みより前に行う。上限超過を明示的に拒否し、active/previousの内容を変更せず再起動で読めることを保証する。既存上限値の引上げや安全検証省略は禁止。
- UTF-8最終byte数の上限直前/同値/超過（32MiB基準）、escapeによる増幅、多バイト文字、失敗後の旧世代・marker・次回正常更新を検証。巨大fixtureの重複生成を避け、必要なら共通検証メソッドの境界単体試験と実際のactivation失敗試験を組み合わせる。単に文字数を測らない。拒否前に取得済みshardがあっても既存世代の保全・キャッシュ予算を維持。
- revision rollback、同一revision異内容拒否、hash/size/UTF8/manifest/ID/source/category、原子的切替、4並列/45秒期限、旧形式互換を維持。正式データや配信先は変更しない。

## R03 中〜高 — 座席・個人メモの非原子的保存
対象 AttendancePlanPage.cs L123–138、ScheduleSqliteRepository.cs L140–166、全呼出元。座席更新とメモ更新が別SQLで、後者失敗時に部分更新となる。
- 同一編集操作に対応する一括更新メソッド（例 UpdateAttendancePlanDetailsAsync）を追加し、座席・メモ・updated_at_utcを1回のUPDATEまたは同一transactionで保存。両値の長さ（200/2000）、key、null/空文字、UTCをDB変更前に検証する。該当なしを明示失敗。現行の個別更新APIに他の呼出元があれば互換性を維持。
- attended、season_ticket_used、試合情報、旧日程、added_at等を上書きしない。日程同期の条件付き更新と競合してもユーザーデータを保護する。編集キャンセルで変更しない。DBエラー/不正入力/存在しないkeyで両項目が旧値のまま、成功時は両項目が新値、他フィールド保持、再読込みを隔離SQLite fixtureで確認。観戦予定の実データを使用しない。

## R04 中〜高 — 日程更新の世代競合
対象 MainPage.xaml.cs RefreshDataAsync L145–390（特にL208–237）、ScheduleCacheStore.SaveAsync、ScheduleSqliteRepository.CommitFetchAsync。保存成功後のgeneration確認に対し保存例外後の画面更新経路に確認漏れがある。保存処理にrefresh cancellation tokenが伝達されない。
- 古いgenerationが成功・失敗・取消のいずれでも新generationの画面（season/title/list/warning/timestamp/loading/filter）を書き換えないよう、await後・例外後の状態変更境界を確認。保存対象のseason key/label/取得結果を処理ごとの不変値として扱う。初回読み込み・手動再更新・シーズン変更・全失敗fallback経路も確認。
- CancellationTokenを保存/必要な下位処理まで伝達するか、同等の安全な競合制御を最小変更で実現。キャンセル済みの古い書込みが後から新しいsnapshotを上書きしないことを確認。すでに開始されたSQLite transactionのキャンセル可否と、正常commit済みのデータを誤ってrollbackしない契約を整理。必要なら同一seasonの取得時刻による古いsnapshotの拒否等を検討するが、時刻・部分失敗の扱いを壊さず既存保存契約を維持する。
- 遅延・競合・保存失敗を決定的に再現するテストを追加。世代Aの保存中にBを開始しAが成功/失敗/取消するケース、別season混入、同一seasonで旧データが後から到着、部分取得と旧成功データの保持、観戦予定の保持を確認。UI harnessがない場合は最小限のテスト可能な制御ロジックを利用し、実画面の確認はローカルに引き継ぐ。

## R05 中 — 選手検索キャンセル後の復帰
対象 PlayersPage.cs L186–206、L369–440。検索開始で_results.Clear()後、検索中にOnDisappearingでcancelされると、復帰時に検索が再実行されず空一覧が残る可能性。
- 新generationの検索結果が確定するまで旧一覧を維持し、世代・取消を確認してから結果を反映。中断した検索を復帰時に必要に応じ再実行する。画面を離れた後の古い結果の反映、取消例外の未処理・fire-and-forget例外、連続検索/絞込み/カタログ更新との競合を確認。不要な全件再検索やUI threadでの重い処理を増やさない。
- 入力中の画面離脱→復帰、連続検索、絞込み変更、更新後の検索、0件結果を決定的なテスト可能範囲で検証。実機でのナビゲーションはローカル残件とする。

## R06 中 — 日程seed/backupの論理的整合性
対象 LeagueOneDatabase.cs L43–68、L253–408、Batch15のDB保全テスト、実際のseed schema/生成ツール/fixture。quick_checkは物理的整合性であり、必要なversion値・tables/columnsの確認を保証しない。
- 実際にGetSummaryAsync/GetScheduleAsync等が必要とするschema、公式seed生成仕様、既存互換versionを確認。必須table/columnとversion情報の存在・妥当性を定義し、置換seed及び復元候補を採用する前に検証する。legacy互換を勝手に切らず、未知versionを誤受入しない。実行されるschema確認のコストも考慮する。
- quick_checkは正常だが必須table/column欠落、version欠落/不正のSQLite fixture、正常seed/backup、復元候補に無効世代が混じる場合を確認。異常seedで既存正常DBを置換しない。無効なbackupを復元しない。既存DBが存在するが不正の場合の挙動もレビューし、確認された欠陥のみ最小修正。旧DBを先に削除しない、正常backup保持、失敗時再試行の契約を維持する。
- 対象はleagueone.dbのみ。schedule-user-v1.db（観戦予定/日程cacheを含む）やユーザーデータへ変更・消去を波及させない。実端末WAL/active reader/電源断は未検証。

## R07 低〜中 — 日程DB backupの保持管理
対象 LeagueOneDatabase.cs L253–293。置換ごとにGUID付きbackupが増える一方、クラス内に保持制限がない。
- 実際の生成頻度、容量、既存cleanupを調べる。副作用が小さい場合に限り、正常な置換・検証が成功した後だけ、leagueone.db専用のbackupを世代管理する。推奨初期方針は直近の有効backupを2世代（存在する範囲）保持し、それより古い対象backupを整理する。より妥当な保持方針が必要なら根拠と影響を報告。利用者の明示した容量要件ではないので固定容量の根拠のない設定は避ける。
- 回復中/失敗時は削除しない。現在DBと保持backupの可読性確認、削除失敗が正常更新を失敗扱いにしないこと、他のDB・ファイルに触れないこと、連続置換と再起動復旧を隔離fixtureで検証。既存実ファイルを対象にした削除試験は禁止。適切な安全策を確定できない場合は保留理由を示す。

## R08 中（文書） — DB構成の誤解を解消
対象 MauiProgram.cs L22–41、AttendancePlanStore.cs、ScheduleCacheStore.cs、ScheduleSqliteRepository.cs、docs/phase0/current-specification.md、local-codex-handover.md、cloud-completion-assessment.md、Android backup_rules.xml/data extraction rules。
- DIと実際のファイルパス・テーブル・削除処理・バックアップ対象を照合。leagueone.dbは同梱seed由来の参照DB、schedule-user-v1.dbは日程cacheと観戦予定を別テーブルで同居させるSQLite。Batch15の置換対象は前者のみ。後者を物理的に分離したりschema変更したりしない。
- 現行仕様と今後の引継ぎ・バックアップ説明を正確化。過去の実施記録は履歴として保持し、必要なら今回の訂正から参照。cacheのみ削除する契約と観戦予定DB全体を削除/復元するリスクを区別する。Android backup除外設定を維持し、未確認の実機復元を成功扱いしない。

## 最終検証
開始時にtools/cloud/env-maui11.shをsourceし、doctor-maui11.shで固定環境確認（SDK11.0.100、workload set11.0.100.1、maui-android11.0.0、JDK17、API37、Build Tools37.0.0）。不足時のみ既存setup手順を使用。既存環境・ライセンス・証明書検証を無断変更しない。
各指摘を再現/根拠→最小修正→対象テスト→差分レビューで検証。全件テスト・coverageは最終製品/テストソースで一度実施。C# 422件成功/skip0、Python26件成功を基準とし、追加分を明記。revision11候補のPython/C# validatorを検証専用パスで実施。analyzer、NuGet直接/間接脆弱性確認。coverage参考値Core93.0/78.1、Infrastructure79.2/61.9、合算84.6/69.7（line/branch%）を記録するが数値目標の追求はしない。
隔離clean worktree等で過去bin/obj/publishを流用せずAndroid Debug build、Release publishを実施。実際のpublish Signed APKとversioned APKを照合。Batch16旧基準SHA-256 54b71220cfcf24f86b91adf268b05939233e8ec73238111f45d6861e770b6cbb、31,908,132 bytesを新成果物として再利用しない。ソースSHA/ビルドログ/linked DLL/assembly-store manifest/APK収録の連鎖で修正反映を確認（hash変化だけでは不足）。APK hash/size/ID/version/API/ABI/permissions/署名/NOTICEを記録。Cloud Debug署名のみ。完全SBOMの再調査・全性能ハーネスの再実行は不要。性能経路に影響する場合のみ該当する固定入力の限定回帰計測を実施。
.NET11/MAUI11、app ID com.tksapec.onerugbynavi2、version 1.0.0/10000、min API24、target API37、arm64-v8a/x86_64、データ互換性、配信URL、権限、backup除外を維持。最終コード変更後のテスト/ビルドが未実施なら成功扱いしない。環境不足・再現不能は具体的理由と残件を示す。

## 記録・Git・完了報告
docs/phase0/batch-17.md（R01〜R08ごとの成立/再現根拠・修正/未修正理由・テスト名/実測・残件）、coverage-batch-17.md、apk-artifact-license-batch-17.md、必要な限定性能記録、current-specification.md、cloud-completion-assessment.md、local-codex-handover.mdを更新。Batch16以前の証拠は履歴として保持。ローカル検証の開始SHAは今回の完了承認後にChatGPTが更新する。実機受入やリリースを承認しない。
本指示をユーザーが渡した場合、開始SHAを祖先とするcodex-work/batch-17への通常commit/pushのみ許可。同名branchがあれば履歴保護。main、過去Cloud branch、local branch、codex-instructions、選手データbranchの変更、force push、merge、PR、release、GitHub Actions起動、APK外部送信を禁止。workflow等でpushがActions起動を招く場合は保留。秘密/鍵/個人データ/APK/候補player-data/巨大ログをcommitしない。git diff --check、staged check、最終コードと検証時点の一致、push後remote SHA、main/選手データbranch不変、clean確認。
日本語でR01〜R08ごとの判定・修正内容・証拠・検証、全テスト/coverage、ビルド/APK反映、レビュー、残件、commit SHA/push、モデル確認可否を報告して停止。Cloud作業の追加Batch、ローカル移行、main統合、正式配布は独断で行わない。

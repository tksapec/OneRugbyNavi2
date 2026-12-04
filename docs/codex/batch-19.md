# OneRugbyNavi2 Batch 19 — ChatGPTレビュー指摘 C01〜C10の原因確認・限定修正

> **実行方式:** Superpowersの `receiving-code-review`、`systematic-debugging`、`writing-plans`、`test-driven-development`、`executing-plans`、`requesting-code-review`、`verification-before-completion` を適用し、各タスクを検証可能な単位で実施する。利用可能な独立レビュアーは修正後の重要な差分レビューに限定する。

2026-12-04
開始: codex-work/batch-18 / 4b3c6c05184533444dd8e9fe2323d2e1b69aac7f
製品・テストの基準SHA: codex-work/batch-17 / 6daf044a439bb0de7ba98b09372bed34c3d02e0d
作業・保存: codex-work/batch-19
main基準: ef71554180084bbbecc5575c14581e7a434b8f1c
選手データ候補（読取専用）: player-data-review/2026-12-02 / 55949e0b6ac47d35fecfc2286908eed0f1d4d57c (revision 11)

## 0. 目的、権限、モデル
ユーザーの方針変更によりCloudでの全368ファイル監査（Batch18）を終了し、ChatGPTによる関連コードの詳細レビューと、その具体的指摘への限定修正へ移行する。Batch18は未完了であり、全体監査完了とは扱わない。開始SHAはBatch18途中成果の最新確認時点で、Batch17からの差分は4監査資料のみ。既存監査台帳・過去結果は履歴として保持し、全体監査を再開・やり直さない。製品を変更するのは本指示に挙げたC01〜C10の成立が確認された問題に限る。新機能、全体再設計、依存更新、カバレッジ数値追求、完全SBOM再調査、データ内容/配信先変更は禁止。重要な範囲外問題は証拠と影響を報告し、独断で修正しない。
モデルは直近の訂正済み指定を継承し、GPT-6.1 Terra・推論強度「軽」。別モデルや推論強度へ無断変更しない。実際の設定確認可否を報告。使用量より品質を優先するが、重複全体監査・不要なレビュアー起動・重複全suiteを避ける。独立レビュアーは必要最小限、設定可能な範囲で同じモデル/軽を使用する。
開始時にAGENTS.md（存在する場合）、ユーザー指示、git status/branch/HEAD/remotes、未コミット変更、開始SHAとBatch17の製品差分、workflowを確認。既存作業を破棄しない。指示書branch参照専用、mergeしない。Batch18がさらに進んでいても今回の固定開始SHAから別branchを作成し、元branchを変更しない。過去監査資料の位置づけを変えない。参照: docs/phase0/full-review-batch-18.md、review-verification-batch-18.md、file-review-ledger-batch-18.csv、batch-17.md、current-specification.md、cloud-completion-assessment.md、local-codex-handover.md、関連テスト。

## 1. Superpowers実行方法
Cloud Codex側で公式Superpowers pluginを有効化し、using-superpowersで開始。インストール済みskillの実際の手順を読み込む。receiving-code-reviewで指摘を現行コード・既存契約と照合、systematic-debuggingで呼出経路・根因・最小再現を確定、writing-plansで以下の順序と受入条件を実装計画に落とし、test-driven-developmentでRED（意図した失敗）→GREEN（最小修正）→必要な整理、executing-plansで順次実行。修正完了後requesting-code-reviewの独立レビューを行い、妥当な指摘のみ修正。verification-before-completionで最終証拠・差分を確認。using-git-worktreesは隔離環境の必要時に適用。既存作業・テスト・コードを破棄する手順やmerge/PR/releaseを行う手順は本指示の制約を優先。TDDのために既存ソースを削除することは禁止。条件付き指摘の再現が不成立なら理由・試験結果を記録し、無理に変更しない。
Superpowers利用不能の場合は原因を報告し停止。独立subagentのみ利用不能なら自己レビューとその制約を明記し、可能な修正・検証を進める。使用skill、実行証拠、版・モデル確認可否を報告。単にskill名を書いたりREADMEを読んだりしただけでは適用完了としない。

## 2. 修正計画（重要度順、関連タスクは一貫性を保つ）
以下のコード行は基準SHAの位置。実際の呼出関係と全関連テストを読んで確認する。テスト名は例示であり、既存命名に従ってよい。最初に再現・期待結果を記録し、最小修正後に同じ試験で合格することを確認する。

### Task A — C01 日程保存キー衝突（P1、Batch18合成再現記録あり）とC07 観戦予定の曖昧識別（P1、静的指摘）
対象: Infrastructure/OneRugbyNavi2.Infrastructure/ScheduleSqliteRepository.cs:48–83,269–337,340–375,443–479,662–701、ScheduleFetcher.cs:688付近、ScheduleTableParser.cs、AttendancePlan.cs:30–46、AttendancePlanFixtureMatcher.cs、AttendancePlanStore.cs、MatchDetailPage.cs:67–80,550–578、ScheduleViewModel/MatchItemと関連テスト。
根拠C01: schedule_fixturesのPRIMARY KEY(season_key,category,match_key)。InsertFixtureRowsは公式ID→コード→season/category/date/kickoff/home/awayをキーにし、曖昧な別行を保持するparser/merge方針と衝突する。Batch18の一時xUnit試験はID/コードなし、同一日時・対戦の年間表3行をScheduleTableParser.Parse→MergeRegularSeason→CommitFetchAsyncで通し、2行目INSERT失敗、先行D2を含むtransaction全体rollback、旧D1/D2 snapshotとseat/note保持を記録（1成功）。試験は削除済みなので永久回帰試験として再構成する。実公式ページの発生は未確認。
根拠C07: AttendancePlanIdentityはID/コード/仮識別の同一キーで別試合を区別できない。MatchDetailPage.OnAppearingはキー一致だけで登録済判定し、解除はキーだけで行う。SaveAttendancePlanAsyncの異ID拒否は両方に公式IDがある場合のみ。曖昧な行の登録・解除・日程自動照合で既存seat/note等を別試合に関連付ける/削除するリスク。実UI未確認。
- [ ] RED: C01の3行合成HTML→実parser/merge→保存を再現。異なる公式IDは維持、コード重複・仮キー重複・順序変化・区切り文字を含む文字列・完全同一行の扱いを確認。旧DB v1→v2移行、legacy JSON importでも同じInsertFixtureRowsを使うことを考慮。期待は曖昧な入力を勝手に同一試合とみなさず、全対象行のpayload/fixture行数・category・score pair・公式IDを保持、他カテゴリも保存成功。真のSQL障害では既存全体transaction rollbackと観戦予定保持が必要。
- [ ] GREEN: 保存内部の行識別と試合の意味的識別を分離。必要な場合は同一base key内の決定的な行識別子（例えば一意な内部ordinalまたは衝突時の決定的suffix）を使用し、公式試合IDを生成/変更せず、既存snapshot JSONを無損失保存する。すべてのmatch_key利用箇所を確認し、内部キー変更が外部識別や観戦予定に波及しないことを証明。必要最小限の既存schema互換修正とし、旧DBを削除/再作成しない。DB schema version変更は既存スキーマでは不可能と確認した場合に理由と移行テストを明記して行う。
- [ ] RED: C07の曖昧候補（ID無しで同一コードの異対戦、同一日時/対戦の複数行）から別試合の登録済判定・上書き/解除が起こり得る経路を確認。曖昧な場合に既存の予定のseat/note/attended/season-ticketを変更・削除しないことをテスト可能な判定ロジックと隔離SQLiteで確認。既存公式IDありの登録/解除、IDなしでも一意な試合、保存済み予定自身の一覧編集/解除、日程変更・再起動・旧版移行を維持。
- [ ] GREEN: 一意性の根拠がない新規登録・別試合からの更新/解除・自動照合は安全側に拒否して理由を表示。公式IDが異なる試合の統合禁止。保存済み予定自体を明示的に選択した操作は維持する。照合判定は可能な限りCore/Infrastructureのテスト可能な純粋ロジックに集約。予定の既存キーを一律再採番したり推測で公式IDを付与したりしない。直接Repository呼出の安全性も確認する。必要なら最小限の情報追加を検討するが、破壊的DB再設計はしない。MAUI画面の実証はローカルへ。
- [ ] 両指摘の関連回帰試験と差分レビュー。既存の重複IDでSQLエラーになること自体を期待したテストは、新しい仕様に照らして修正が必要な場合のみ根拠を記録し、真のSQL失敗でrollbackする独立試験を残す。

### Task B — C06 破損JSONでprevious復旧が中断（P1、静的）とC09 commit後の誤失敗（P2、静的）
対象: Infrastructure/OneRugbyNavi2.Infrastructure/PlayerCatalogDistributionService.cs:86–112,188–198,222–231,268–301,353–448,478–569,670–675、Core/OneRugbyNavi2.Core/PlayerCatalogParser.cs、PlayerCatalogLoader.cs、PlayersPage.cs:265–326、PlayerCatalogDistributionTests.cs。
C06根拠: ReadEnvelopePathAsyncはIOException/UnauthorizedAccessException/JsonException/InvalidDataException/FormatExceptionのみをnullへ変換。ParseManifestのGetInt（TryGetInt32）、非object要素へのTryGetProperty、categoryDefinitions/legacyCategoryCodesのvalue.GetString()は型異常でInvalidOperationExceptionとなり得る。辞書Addへの重複season定義でArgumentExceptionもあり得る。currentの不正入力が例外で抜けるとpreviousに到達しない。EnforceShardCacheBudgetAsyncでもmanifestを直接解析して同様に抜ける可能性。hash不一致は既存検査で拒否されるので、旧形式hashなしまたは内容とhash整合済みの論理不正fixtureを使用し、例外経路を実際に通す。
- [ ] RED: 正常previousと論理不正current（数値欄を文字列/配列、teams/shardsに非object、カテゴリ配列に数値、重複定義キー、必須値欠落）を用意し、LoadCachedCatalogAsync/LoadCachedAsyncが正常previousを返すこと、次の有効revision更新が可能なことを検証。通信manifest不正では既存世代維持と明確な失敗、キャンセル伝播を期待。既存envelope hash/size/UTF8/manifest/shard/カテゴリ/ID/source/rollback検証を維持。
- [ ] GREEN: JSON shapeと重複を入力境界で明示検証してInvalidDataException等の契約された不正入力に正規化する。nullや0への黙示変換で必須数値欠落を正当化しない。過度に広いcatch(Exception)で取消、プログラミング欠陥、資源不足を隠さない。正常previousを削除しない。budget保護判定の不正envelopeでも復旧を阻害しないことを確認する。旧形式との互換性と既存hash補完を維持する。
C09根拠: ActivateEnvelopeAsyncでcurrentを切替後、同じ45秒tokenでWriteMarkerAsyncとCleanupShardCacheAsyncを実行。取消や後処理例外が発生すると、サービスは失敗を返してもディスク上は新世代。PlayersPageの失敗メッセージ・表示世代と再起動後の実データが食い違う可能性がある。
- [ ] RED: 実activation前の取消/例外と、切替完了後のmarker/cleanupでの取消・I/O失敗を区別する決定的fault injectionを用いる。前者はactive/previous/marker保全、後者は確定した新世代に整合した更新結果と再読込、残存shardは次回安全に整理、正常世代を壊さないことを期待。UI callerのWaitAsync取消と共有更新そのものの状態も区別。
- [ ] GREEN: commit境界を明確化し、必須検証は切替前に完了。切替後の回復可能な後処理失敗だけをbest effortとして扱い、確定済み更新を未反映と誤報しない。期限の無制限延長、無期限background処理、例外の一律握り潰しは禁止。markerがなくても既存envelopeでv2導入判定できる契約を維持。正常旧世代を壊さずに再試行できることを確認。

### Task C — C02 第3世代shard容量（P2、条件付き、現規模での発生未確認）
対象 PlayerCatalogDistributionService.cs:13–16,112–199,233–266,386–448、PlayerCatalogDistributionTests.cs。
active/previousの保護shardだけで予算32MiBに近づき新shardを保存できない場合、更新は拒否される。新世代のshardはprotectedではないので単純な3世代合計超過だけでは失敗といえない。ChatGPTがrevision11候補manifestを確認した実測値は27shard、合計3,289,186 bytes、最大161,697 bytes、1,451選手（3世代同規模でも32MiB未満）。1世代上限16MiB、1shard512KiB、envelope32MiB、cache32MiB。現状の障害とは断定しない。
- [ ] 上限近傍の互いに異なる3世代、保護shardと新shardが予算を超える境界を合成fixtureで再現。旧世代の読込みはenvelopeから可能で、shardは再取得用キャッシュであることを実コードで確認。既存Batch12/14の削除失敗・実容量・旧世代保持契約を維持する。
- [ ] 上限内の有効世代が任意の更新順序で成立すべきかを現行仕様と照合。安全な限定改善が可能な場合のみ、例えば「保護shardで満杯の場合に検証済み新shardを永続化せず今回のメモリ処理に使用」等、キャッシュ最適化と必須世代保全を分離する方式を検討する。容量超過を許す・保護shard強制削除・安全性低下・削除失敗の隠蔽は禁止。実際の失敗原因がI/Oや削除失敗の場合は既存エラー契約を守る。再現と必要性が成立せず、現行の安全な拒否が仕様に合う場合は修正不要/将来残件とする。大規模な3世代再設計は行わない。

### Task D — C03 backupの世代順（P2、条件付き）
対象 LeagueOneDatabase.cs:257–313,364–455,DatabaseVersion.CompareTo、ScheduleCacheStoreTests.csのDB保全試験。
- [ ] RED: 有効な異なるDB世代に対してmtimeを逆転/同値にする隔離fixture。正常currentの後処理で最新2世代を残すこと、current不存在時に意図した最新有効世代を選択すること、無効backup保持、復旧/置換失敗時に削除しないことを確認。
- [ ] GREEN: OS mtimeだけに依存しない決定的な順序を定義（実際のDatabaseVersionと置換時に付けたファイル名のUTC日時等の信頼できる情報を使用、同値時のtie-breakを定義）。既存の旧形式backupと互換。version優先とbackup作成順の意味の違いを明記し、より新しい有効データを誤削除しない。正常DB検証後だけ整理し、権限失敗で正常更新を失敗扱いしない。別DB/ユーザーデータに触れない。WAL/実機電源断は残件。

### Task E — C04 初回日程ロードとrefresh競合（P2、静的）・C05 選手ページ非表示中の処理（P3/P2、静的）
対象 MainPage.xaml.cs:82–155,645–664,999–1024,1085–1088、PlayersPage.cs:187–263,265–326,377–475、HomePage.cs:224–227。
C04: InitAsyncのcache await後に世代照合がなく、後発の手動/season refreshを古いcache表示や初期refreshが上書きしうる。初期中にHomePage経由のSelectCurrentSeasonAndRefreshAsyncも呼ばれ得る。C05: 初回選手ロード中に離脱しても完了時に検索・自動更新が開始され得る。共有カタログ更新自体の継続は意図的な設計なので障害と断定しない。
- [ ] RED: 遅延した初期cache read→ユーザーによる手動/季変更→初期結果到着、旧cache成功/失敗双方で後発ユーザー操作を保持。loading/message/filter/title、同一season/別seasonの表示とsnapshotを確認。R04のtransaction実行中取消を実際のSQLiteで可能な範囲で追加確認（旧テストは開始前取消）。同じDB gate、最後のcommit前取消とcommit済み結果の区別を維持。
- [ ] GREEN: 初期読込も世代/取消の所有権を共有し、後発ユーザー操作を優先、古い初期結果による新refresh開始を阻止。画面状態反映前の世代guard、初期例外観測、失敗時再試行を維持。
- [ ] RED/GREEN: C05はvisibility/appearance generationを使い、非表示の旧画面での自動開始・UI反映を必要な範囲で抑止し、復帰時に確定カタログと検索条件を表示。共有サービス更新を不用意に取消しない。初回ロード→離脱→復帰/再離脱、連続検索、カタログ更新とfilter競合、0件、取消と例外観測をテスト可能な制御ロジックで確認。既存R05の一覧保持を壊さない。未確認のMAUI navigation/TalkBack等は引継ぎへ。実機依存で根因を確定できない場合は実証可能な範囲だけ変更し、残件を明記。

### Task F — C08 ロゴの破損cache再取得（P2、静的）
対象 ImageAssetCache.cs:18–50,53–150,248–292、AssetImageResolver.cs、TeamListPage.cs:105–139、既存画像検証テスト。
- [ ] RED: 有効画像のSHA-256をファイル名に持つ既存ファイルを破損させ、同じ正規画像bytesを取得したとき、既存破損ファイルを表示に返さず正常bytesで回復すること。ファイル内容が別の正常画像（signature/boundsは正常だがhash違い）の場合、書込み失敗、同時取得も確認。実ネット通信ではなく隔離fixtureとfake response/必要最小限のテストseam。
- [ ] GREEN: 既存ファイル再利用時にサイズ・signature/bounds・実hash一致を確認。異常時は検証済みbytesを一時ファイル経由で安全に置換し、置換/競合失敗時に未検証pathを返さない。metadataは成功確認後に更新。旧正常fallbackを維持し、R01のUriImageSource廃止、host allowlist、redirect拒否、8MiB制限、画像寸法、4並列、画面期限を維持。画像decode/実描画は実機残件。

### Task G — C10 日程キャッシュ削除の部分失敗（P3/P2、静的）
対象 ScheduleSqliteRepository.cs:377–387、ScheduleCacheStore.cs:235–250,260–278、MainPage.xaml.cs DeleteCacheAsync、関連テスト。
現行DeleteAllAsyncはsnapshotとfixtureを別々のDELETEでtransactionなし。後者が失敗すると部分削除となり得る。SQLite削除後にlegacy JSON削除が失敗すると、残ったlegacyが次回importされて削除済みcacheが再出現する可能性。観戦予定の消失とは別問題。
- [ ] RED: 隔離DBで2番目のDELETEにtrigger等で故障を注入、両テーブルが元の状態か一貫して削除済みであること、attendance_planのseat/note保持を確認。legacy削除失敗を再現できる場合は再読込/再起動時の復活とメッセージを確認。
- [ ] GREEN: SQLite内の2削除は同一transaction。DBとfilesystemを単一atomic transactionと断定せず、legacy移行と削除の競合/部分失敗を安全に処理する（適切な順序・明示的な失敗状態・再試行、必要なら小さな永続状態を検討）。成功報告時に旧legacyから削除済みsnapshotが再importされないことを確認。schedule-user-v1.dbファイル全体、観戦予定、favorite、leagueone.db、他ファイルは削除しない。過度な設計変更が必要な部分は保留理由と受入条件を報告。

## 3. 最終検証と完了条件
固定MAUI11環境の既存手順（tools/cloud/env-maui11.sh、doctor-maui11.sh、README.md）を確認。SDK11.0.100、workload set11.0.100.1、MAUI11、JDK17、Android API37/Build Tools37.0.0を維持。環境不足は具体的理由を報告、無断のライセンス承諾/代替SDK/設定変更は禁止。
各タスクのRED/GREEN/回帰結果を記録し、最終製品・テストソースで全C# suite/coverage（revision11候補を検証専用入力、431成功/失敗0/skip0を比較基準）、Python全suite（26成功基準）、revision11 Python/C# validator、analyzer、NuGet直接/間接脆弱性スキャンを実施。全suiteとcoverageの無用な重複実行を避ける。R01〜R08の既存修正の回帰、特にprevious実在時のoversized envelope、取消途中のDB保全、mtime逆転の検証を上記タスクに含める。coverageの参考目標は完了条件にしない。
隔離clean worktreeからDebug buildおよびsingle-node Release publish（MSBuild /m:1）を行う。過去の並列publish無診断exit1/旧artifact誤参照を踏まえ、詳細ログ・exit code・生成物を特定。Batch17 APK 32,592,298 bytes、SHA-256 9c1b44c90214aeed11df017310b568506011fda1243b4c86f4f3ab312dd829d0は比較基準であり今回成果物として流用禁止。最終ソース→linked app/Infrastructure/Core DLL（該当範囲）→assembly-store→APK収録を追跡、hash/size/application ID/version/API/ABI/permissions/debug署名/NOTICEを記録。製品・テスト変更後に再実行していない検証は成功扱いしない。完全SBOM/性能ハーネスの全反復は不要、性能経路に影響する場合のみ限定回帰計測。
app ID com.tksapec.onerugbynavi2、version 1.0.0/10000、min API24、target API37、arm64-v8a/x86_64、既存データ互換性、配信URL、権限、backup除外、検証用Debug署名を維持。正式署名/権利/配布、実機/Emulator/TalkBack/実端末WAL/電源断/旧版更新/復元、個別選手事実確定は別工程。
独立レビュアーにはC01/C07の内部保存キーと観戦予定の識別境界、C06/C09の入力/commit境界、C02〜C05/C08/C10の条件付き指摘に対する根拠・副作用・テスト品質、最終差分を渡す。指摘は成立/不成立/未確認を照合して修正する。監査の網羅性ではなく今回の修正・検証の完了を判定する。

## 4. 記録、Git、報告
docs/phase0/batch-19.md（各C01〜C10の根拠・再現・RED/GREEN・修正/不成立/保留理由・テスト名・実測・残件）、coverage-batch-19.md、apk-artifact-license-batch-19.md、必要な限定性能資料、current-specification.md、cloud-completion-assessment.md、local-codex-handover.mdを更新。Batch18の4監査文書と台帳は未完了の履歴として保持する。実機受入・全体監査完了・リリース準備完了とは扱わない。Local 01の開始SHAはChatGPTの修正完了承認後に改訂する。
ユーザーが本指示を渡した場合、開始SHAを祖先とするcodex-work/batch-19への通常commit/pushのみ許可。同名branchが既にあれば履歴を保護。main、Batch1〜18、local branch、codex-instructions、選手データbranch変更、force push、merge、PR、release、GitHub Actions起動、APK外部送信は禁止。workflow等でpushがActions起動を招く場合は保留。秘密/鍵/個人データ/APK/候補player-data/巨大ログ/plugin本体・設定はcommitしない。git diff --check、staged check、最終コードと検証時点の一致、push後remote SHA、main/過去branch/候補branch不変、clean確認。
日本語でC01〜C10ごとの判定と根拠、最小修正、RED/GREENと回帰結果、Superpowers適用skill/独立レビュー/モデル確認可否、全テスト/coverage/validator/analyzer/脆弱性、build/APK反映、未確認・保留事項、commit SHA/pushを報告して停止。追加監査、追加Batch、ローカル移行、main統合、正式配布を独断で開始しない。

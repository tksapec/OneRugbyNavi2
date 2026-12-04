# Batch 20 — ローカル移行前の最終限定修正・統合検証
2026-12-05
開始: codex-work/batch-19 / e4717992fcf6b1a5788e5fee8ba66ac5617ad4bc
作業・保存: codex-work/batch-20
main基準: ef71554180084bbbecc5575c14581e7a434b8f1c
選手データ候補（読取専用）: player-data-review/2026-12-02 / 55949e0b6ac47d35fecfc2286908eed0f1d4d57c (revision 11)

## 0. 目的と運用
Batch19の主要修正と検証記録をChatGPTが静的に再確認した。観戦予定の識別保護と選手キャッシュ復旧に残る具体的な条件付きリスク、選手画面更新の競合、previous実在時の容量試験不足を一括で調査・修正・検証する。対象はC18〜C21。全368ファイル監査（Batch18）や過去Batchの全面再実施は不要。目的のないカバレッジ改善、性能再設計、依存更新、機能追加、正式データ修正をしない。
ユーザーの指示に従い大きめの一工程とする。原因調査、再現、実装、対象テスト、独立レビュー、指摘修正、最終回帰、クリーンビルド、APK確認、ローカル引継ぎ資料更新、commit/pushまで一度の指示で実施し、個別タスクの途中承認を要求しない。重大な仕様判断、ユーザーデータ・権限の危険、環境/利用制約で続行不能の場合だけ該当箇所を保留し、可能な独立作業を続行する。中断時も成果と再開位置を記録。根拠が成立しない指摘は変更しない。条件付きリスクを実障害と断定しない。
原則GPT-6 Luna、推論強度「低」（軽/Low）。ユーザー明示指定なしに別モデル/推論強度へ変更しない。独立レビュアーも設定可能な範囲で同じ方針。設定が取得不能なら断定しない。詳細指示はGitHubで管理。
Superpowersを実使用。using-superpowers、receiving-code-review、systematic-debugging、writing-plans、test-driven-development（意図したRED→最小GREEN→整理）、executing-plans、requesting-code-review、verification-before-completionを適用。独立レビュアーは修正差分の重要範囲に限定、報告された指摘は主担当が根拠確認し、妥当なものは同一Batch内で修正・再検証する。使用skill/独立review実績・確認可能なモデルを記録。plugin利用不能は原因を報告し停止。独立レビュアーだけ不能の場合は自己レビューと区別し可能範囲を実行。既存作業の破棄・merge等を求めるskill手順は本指示の制約を優先。
開始時にAGENTS.md（存在する場合）、ユーザー指示、status/branch/HEAD/remotes、workflow、未コミット変更を確認。指示書branch参照専用。docs/phase0/batch-19.md、coverage-batch-19.md、apk-artifact-license-batch-19.md、current-specification.md、cloud-completion-assessment.md、local-codex-handover.md、関連テストを参照。Batch19までの資料は履歴として保持。

## 1. C18（高） — 観戦予定の時間をまたぐ識別衝突と操作保護
対象: Infrastructure/OneRugbyNavi2.Infrastructure/AttendancePlanFixtureMatcher.cs L17–59、AttendancePlan.cs L30–46、ScheduleSqliteRepository.cs L48–89,L105–143、AttendancePlanStore.cs L55–140、MatchDetailPage.cs L24–42,L76–94,L570–605、呼出元Home/Main/AttendancePlanPage、関連テスト。
根拠: Batch19で同一候補集合内の重複を防ぐHasUniqueScheduleIdentityと直接SaveAttendancePlanAsyncの異対戦拒否を追加した。しかしFindUniqueMatchIndexは公式IDなしの場合、コード優先のPlanKey一致と候補数だけで決定する。更新前の試合Aが消え、同season/category・同MatchCodeの別対戦Bだけになった場合、現在集合では一意でもAとBは別試合。AttendancePlanStore.LoadAndRefreshAsyncはこのmatchから既存planのチーム/日時等を更新し、RefreshAttendancePlanAsyncはtimestamp一致を確認するが異対戦の拒否はない。予定詳細への自動リンクにも同じmatcherを使う。通常の試合詳細のOnAppearingはkey一致のみで登録済みとし、ToggleAttendancePlanAsyncの解除はkeyだけで行う。既存のseat/note等が別試合に関連付けられる、または解除される可能性。実公式データでの発生・実UIは未確認。
- RED: 旧Aの保存後、同じcodeを使う異対戦B一件だけの新snapshot。matcher、既存予定の自動更新、詳細画面の登録/解除判定、Repository境界を検証。現在のテストReused_match_code_for_different_provisional_fixtures_is_ambiguousは2候補同時存在であり、Reused_provisional_attendance_key_cannot_overwrite_a_different_fixtureはSaveのみなのでこのケースを追加。seat/note/attended/season_ticket/added_at/updated_at/元試合情報の保持をassert。旧画面が保持した候補やplanが新たな更新で古くなった場合も調べる。仮キーの区切り文字衝突も確認。
- GREEN: 意味的な照合の一貫性を持たせる。公式IDを優先し、同ID・season/categoryの正当な日程変更は維持。公式IDがないときはcode単独で別対戦を同一とみなさず、season/categoryと対戦チームの同一性等の根拠を要求。既存のSeasonCatalogによる確実な同義名/年度別チーム名の扱いを考慮し、曖昧なaliasや別チームを推測統合しない。同一code・同一対戦の日程変更で別試合と区別できない場合は既存仕様とテストを照合し、証拠のない識別は安全側に保留。公式IDを推測生成しない。
- UIの通常試合詳細で、保存済みplanと対象試合の意味的整合を確認してから登録済み表示・解除を許可。照合失敗、DB読込失敗、古い状態は追加/解除を安全側に抑止して理由を表示。解除直前にも現在のplanと対象の同一性を確認し、可能な限りRepositoryの同一gate/transactionで条件付き削除（比較対象のキー/識別情報/更新時点等）を行いTOCTOUを防止。予定一覧から明示的に選択した保存済みplan自身の編集/解除は維持する。保存済みplanを起点とする詳細では誤った現行試合に自動リンクしない。
- Repositoryの自動refresh経路でもprovisional keyの別対戦への再利用を拒否する。ユーザー編集のoptimistic concurrencyと既存の個別/一括保存を維持。任意キーを使う既存legacy/fixture等の互換性を調べ、既存plan_keyの一括変更・DB削除・破壊的移行をしない。保存用内部行キーC01とは分離する。
- 公式IDあり、同一仮識別の正当な変更、コード無しfallback、異なるseason/category、D1/D2/D3/Replacement/Other、一意/重複、更新前後の衝突、保存済み予定の明示編集/解除、古い画面からの競合、日程変更・再起動・migration・SQL失敗時rollbackを関連fixtureで回帰。実画面はローカル受入へ。必要な仕様判断が残る場合は誤操作防止側の最小対応と未解決条件を報告。

## 2. C19（中〜高） — 不正catalog shapeでprevious復旧が中断
対象 PlayerCatalogDistributionService.cs L293–320,L338–367、PlayerCatalogModels.cs、PlayerCatalogParser.cs L49–80、PlayerCatalogCache.cs、PlayerCatalogLoader.cs、PlayerCatalogDistributionTests.cs/PlayerCatalogTests.cs。
根拠: C06はmanifestの型異常を正規化したが、CacheCatalogMatchesManifest→DefinitionsEqualはactual.Countとcodes.SequenceEqualをnull guardなしで実行。PlayerCatalogDocumentのCategoryDefinitions/LegacyCategoryCodesは初期値付き非nullableだがJSONの明示null（または辞書値null）は型の注釈だけでは防げず、TryValidateは主に選手を検証する。hashなしの既存互換envelope、またはhash整合済みの論理不正envelopeでNullReferenceException/ArgumentNullExceptionが漏れ、正常previousへ到達しない可能性がある。
- RED: 実際にv2のrevision7→8など2世代を生成し、current CatalogJsonのcategoryDefinitions/legacyCategoryCodesをnull、対象seasonのlistをnull、必要に応じnull要素/不正shapeへ変更してhashを整合させるか既存旧形式を使う。hash不一致だけで拒否する試験にしない。LoadCachedAsync/LoadCachedCatalogAsyncと次の有効更新の両方でpreviousの正常データ保持・再試行成功を確認。選手データの既存null検証、取消、manifestとcatalogの不一致も確認。
- GREEN: 型付き入力の境界で明示的にnull/必要shapeを検証し、falseまたは既存InvalidDataExceptionの契約へ変換。v2の必要な定義とmanifest一致を維持し、正当なv1旧形式（定義欄省略・既存既定値）を拒否しない。広範囲catch(Exception)で取消やプログラミング欠陥を握り潰さない。post-commit cleanupで同じ不正形状があっても新有効世代の結果を誤報しない。R02/C06/C09、hash/サイズ/UTF8/rollback/previous復旧を維持。

## 3. C20（中） — 選手更新中の再表示と多重実行
対象 PlayersPage.cs L188–218,L220–271,L273–339,L400–465、既存PlayerCatalogDistributionService共有更新。
根拠: OnAppearing L199は_loaded && !_loadingでupdate buttonを有効にする。UpdateCatalogAsyncは_loadingまたはbutton無効をguardにし、独立したupdate-in-progress flagがない。更新中に離脱→復帰するとボタンが有効になり、更新処理を重複起動し得る。v2共有InFlightはnetwork dedupするが、同一画面での結果適用、finally、検索、v1 fallbackは必ずしもdedupされない。非表示中のUpdateCatalogAsync完了時もRefreshResultsを開始し得る。実機発生は未確認。
- RED: 遅延更新、画面離脱→復帰→手動/自動再更新、v2/v1 fallback、成功/失敗後再試行の状態遷移を決定的なテスト可能制御ロジックで検証。更新中は新しい更新を開始しない、button/loading状態は更新完了に一致、非表示で古い検索/UI反映を開始しない、復帰後に最新有効カタログと検索条件を反映。既存の初回load中の離脱・復帰の回帰も確認。
- GREEN: 更新中状態を画面表示状態/初回読込と分離し、UIのbutton状態のみを排他条件にしない。既存共有serviceの更新自体を画面離脱で不用意にcancelしない。確定catalogの保持と画面への反映を分離し、復帰時に必要な再検索。例外観測、失敗時retry、ユーザー検索条件、24時間/30分の自動更新抑制、一覧保持を維持。大規模UI再設計不要。実navigation/TalkBackはローカルへ。

## 4. C21（検証不足） — previous実在時の上限超過
対象 PlayerCatalogDistributionTests.cs L24以降 Oversized_envelope_activation_preserves_current_previous_marker_and_allows_retry、ActivateEnvelopeAsync L372–398。
既存試験は初回世代だけを生成しprevious不存在を確認する。R02で指示したactive/previous双方が存在する状態をまだ実証していない。
- 2正常世代を実際に作成し、両envelope/markerの存在・内容を確認。32MiB超のactivation拒否後に両ファイルとmarkerがbyte同一、旧世代読込可能、次の正常更新が成立することをassert。境界値同値/前後の既存試験と重複巨大allocationは避ける。既存実装が正しければ製品変更不要。C19関連試験と安全にfixture共有できる範囲だけ共有する。

## 5. Batch19までの引継ぎ確認と最終ゲート
C01内部行キー、C02保護cache容量、C03時刻順、C04初期日程とrefresh、C05非表示、C06型異常、C07全カテゴリ、C08画像hash、C09commit後、C10キャッシュ削除、C12〜C16工具/cleanup、C17計測整合の既存契約を維持。C11は将来iOS対応。C17過去値は未確定のまま。既存v1 validatorの代表歴source attribution 2件はBatch18以前からの同一内容（記録上）で、選手データを変更して解消しない。修正後v1 validatorも一度実行し、既知2件と完全一致か・追加エラー有無を記録。データ候補revision11は読取専用、正式採用/公開/事実修正は別工程。
Cloud固定環境 tools/cloud/env-maui11.sh、doctor-maui11.sh、README.mdを使用。SDK11.0.100、workload set11.0.100.1、MAUI11、JDK17、API37/build tools37.0.0を維持。無断install/ライセンス承諾/SDK変更禁止。
最終製品/test treeでC#全suite/coverage（448成功/0失敗/0skip基準、Core＋Infra85.2/70.3%参考）、Python全suite（29基準）、revision11候補Python/C# validator（1451人/27チーム）、analyzer、4projectのNuGet直接/間接脆弱性scan、関連performance self-check（変更時のみ）を実施。対象RED/GREENと独立レビュー指摘修正後に最終suiteをまとめて行い重複実行を抑える。全性能benchmark、完全SBOM、全体監査の再実施不要。R04のtransaction途中取消など既存実機残件は、今回修正経路に関わる範囲を除きローカル受入へ。
隔離clean worktreeでDebug build・single-node Release publish。Batch19はDebug/Releaseで無診断MSBuild/linker異常終了があり再試行成功、根因未特定。成功実績の -m:1 -nodeReuse:false -p:UseSharedCompilation=false と詳細ログを参考に、古いartifactを再利用しない。APKのsize/hash、versioned copy、app/Core/Infra linked assemblies→assembly-store→APK両ABIの由来、ID/API/ABI/permissions/debug署名/NOTICEを確認。Batch19比較値 32,596,394 bytes、SHA-256 59fbb307eccb1e4d68f10962b0457882ac46bf5a34dd84d8ec3eba97ddba4f6d。今回hashが変わるだけでは反映証拠としない。最終検証時の製品/test SHAまたは固定tree/blob hashを記録し、最終commitまでの差分が文書のみ等と確認する。未実施検証を成功扱いしない。
app ID com.tksapec.onerugbynavi2、version1.0.0/10000、minAPI24、target37、arm64-v8a/x86_64、配信URL、権限、backup除外、既存データ互換性を維持。実機、旧版更新、WAL/active reader/電源断/backup/restore、正式署名/配布権利は未確認のまま明示。

## 6. 成果物・Git・完了報告
docs/phase0/batch-20.md（C18〜C21の成立/不成立、根拠、再現RED/GREEN、修正、テスト、残件）、coverage-batch-20.md、apk-artifact-license-batch-20.md、current-specification.md、cloud-completion-assessment.md、local-codex-handover.mdを更新。引継ぎに実機受入優先順、観戦予定保全・選手画面離脱復帰・オフライン・旧版移行・API24・TalkBack等、既知v1データエラー、MSBuild失敗根因未確定を含める。Cloud追加作業を増やさず、確認不能な端末事項をローカルへ集約する。Cloud完了判定は重大未解決リスクに基づく。正式配布/実機作業は承認しない。
ユーザーが本指示を渡した場合、codex-work/batch-20への通常commit/pushのみ許可。同名branchがあれば履歴を保護し、既存作業を破棄しない。main、Batch1〜19、local branch、codex-instructions、選手データbranchを変更しない。force push、merge、PR、release、GitHub Actions起動、外部送信禁止。workflowがpushで起動する場合は保留。秘密/鍵/個人データ/APK/候補player-data/巨大ログ/plugin本体をcommitしない。diff check、staged check、remote SHA一致、各保護branch不変、clean確認。
日本語でC18〜C21の判定・根拠・再現/修正/テスト、独立レビューと対応、全検証、APK、未確認/制約、モデル/skill確認可否、commit/remote SHA、Cloud終了とLocal移行可否を報告し停止する。追加Batch・ローカル移行・main統合・正式配布を独断で開始しない。

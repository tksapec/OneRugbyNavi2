# OneRugbyNavi2 統合バッチ14 — データ保全・重要異常系の実証とCloud作業収束

2026-12-02
開始: codex-work/batch-13 / 847836fbb95558f4dc30fc3a15e37bcc78506075
保存: codex-work/batch-14
main基準: ef71554180084bbbecc5575c14581e7a434b8f1c
選手データ候補（読取専用）: 55949e0b6ac47d35fecfc2286908eed0f1d4d57c (revision 11)

## 0. 方針
Batch13の成果を承認するが、Cloud完了とはしない。Batch13は選手同期の最適化とNOTICE改善が中心で、DB/日程/チームの重要異常系に実質的な進展がなく、Infrastructure branchは61.5→61.4%。今回は異常系の実証・データ保全を最優先とする。性能の参考目標を追うためにテストを後回しにしない。既往Batch1～13の証拠を再利用し、全面書換え、根拠なしの最適化、無制限の網羅率向上、不要な全体再調査を禁止。
開始時status/HEAD/branch/origin、AGENTS.md、ユーザー指示を確認。既存作業を破棄しない。指示書ブランチをmergeしない。docs/phase0/batch-13.md、coverage-batch-12/13.md、performance-batch-13.md/json/csvとbaseline、apk-artifact-license-batch-13.md、apk-artifact-sbom-batch-13.csv、cloud-completion-assessment.md、local-codex-handover.md、current-specification.md、レビュー台帳、docs/player-data-maintenance.mdを参照。
原則GPT-6 Luna・軽。必要時のみ同一モデル内で推論強度を上げ、上位モデルへの変更は明示許可。GPT-6.1 Terraを超えるモデルはユーザー明示指定時のみ。設定を確認できなければその旨を報告。サブエージェント原則なし。必要な品質を保ちつつ利用量を抑える。
アプリID、.NET11/MAUI11、min API24、target API37、arm64-v8a/x86_64、保存データ/配信URL/署名設定、権限・backup除外、選手データ契約を維持。選手事実・正式配信はChatGPT担当。実機/正式署名/公開/main統合は別工程。

## A. データ保全・異常系（必須、最優先）
Batch13 Core line/branch 93.0/78.1%、Infrastructure78.4/61.4%、合算84.3/69.5%。C#409成功、Python26+7 subtests成功。coverage目安Infra branch70%、合算75%を維持するが達成自体を必須条件にしない。対象クラスごとに未網羅の重要分岐、既存テスト、再現方法、失敗時契約を先に表にし、既存テストと重複しない追加を実施。次の各群について、実際のコード上の到達可能な高影響ケースを少なくとも一つずつ実証するか、既存テストで十分である根拠・再現不能の理由と代替証拠を記録する。数値だけを上げるテストは禁止。
- LeagueOneDatabase: seed/manifest不整合、破損/異なるversion、初期化失敗・競合、旧DB保全、再配置/rollback、失敗後再試行。実際に永続データを比較し、既存DBが破棄されないことを確認。元ファイルを変更しない隔離fixtureを使用。
- ScheduleCacheStore / ScheduleSqliteRepository: legacy混在、破損JSON/DB値、I/O/transaction途中失敗、rollback、idempotent migration、部分取得、容量制限。観戦予定seat/note、公式ID、得点ペア、同期済みデータの保全を失敗後/再試行後に確認。
- PlayerCatalogDistributionService / PlayerCatalogParser / PlayerCatalogCache: cache削除失敗、容量、期限・timeout・cancel、旧世代復旧、世代切替前後の中断、並行更新、同一revision異内容拒否。Batch12の削除成功後のみ減算する処理を決定的に検証する。rootでOS権限拒否が自然再現できなければ最小限のI/O seamまたは制御可能なfault injectionを検討し、実装の分岐自体をテスト（mockだけで実際の復旧処理を省かない）。Batch13の型付きTryValidateと旧serialize→parse経路について、欠損/null/境界/重複/カテゴリ/出典/不正値、JSON roundtrip、再起動時envelope読込みで受入契約が変化していないか検証。可変な戻り値を次世代の信頼済みキャッシュとして使用しない。
- TeamCatalogParser / ScheduleFetcher: 不正source URI/redirect、壊れたHTML、section/fallback混在、空・部分取得・timeout、曖昧fixture・異なる公式ID、延期/中止/順延、将来季。固定fixtureで検証し、公式サイトへの不要な反復アクセスや実データ書換えを行わない。
既存仕様を勝手に変更しない。判明した不具合は再現→最小修正→回帰。高リスク未確認事項を数値目標未達と一括にせず、分岐ごとのテスト名、期待/実測結果、データ保全証拠、未確認理由・次の検証方法を記録。coverageは同じmodule集計・候補データで比較し、分母変動も区別。UI/PythonはC# coverage対象外。

## B. 性能（Aを優先したうえで限定的に実施）
Batch13同環境比較（前→後、平均累積managed allocation bytes/op）initial 133,936,818→141,871,630 (+5.9%)、no-change 52,592,032→52,588,621、one-shard 305,875,211→283,662,710 (-7.3%)、all27 329,572,269→307,368,998 (-6.7%)、oversized 305,748,432→283,526,739 (-7.3%)。全shard解析stageは約12.8MBで、one-shard全体約284MBの主因と断定しない。envelope load/validate/serialize、catalog生成と保存、GC等の計測区間を分離して残存コストを定量化。initial悪化の再現性を確認。既存ハーネスで同条件baseline/afterを取得し、CPU負荷の揺れを考慮。dotnet-trace等が利用できなければ既存カウンタを使用し制約を記録。時間差を確定できないときは断定しない。
安全に省略可能な重複が実証され、効果が変更リスクを上回る場合にのみ最小修正。30%削減は参考目標であり、永続化方式・データモデル・信頼境界を大きく変更して達成する必要はない。大規模設計変更が必要なら設計案/根拠/受入条件を残して停止し、独断で実装しない。no-change、one-shard、oversized、initial、all27、SQLite migrationの回帰を同条件で確認。revision rollback拒否、同一revision異内容拒否、全検証/hash/UTF8/size/manifest/ID/category/source、原子的切替、active/previous保護、容量上限、4並列/45秒deadline、cancel、旧形式互換を維持。候補データを製品へコピーしない。累積managed allocationはピークRAMではない。時間/割当/通信/GC取得可能範囲を報告。微小差を追い続けない。

## C. SBOM/NOTICE（範囲限定）
Batch11～13の調査・123 package metadataと34 artifactの証拠を再利用。残りlibassembly-store.so 2、libcoreclr.so/libclrjit.so 4、DEX2、assembly store個別assemblyについて、runtime pack・MSBuild resolved items・Android中間生成物・利用可能な公式解析ツールを一巡し追跡。strip等の変換があるならビルド経路を根拠とし、hash不一致を隠さず、同一binary確認と出自推定を分離。DEXのclass帰属は根拠が得られる範囲で、集約物の完全な一対一対応を無理に要求しない。厳密同定不能なら確認した手法・結果・制約・次に必要な資料を残して打ち切る。LICENSE/NOTICE不足が確認できれば補う。Batch13追加のMIT noticeが最終APKと一致することを確認。画像/ロゴの出典・権利確認は法的判断と分離、無断削除・置換・公開しない。完全SBOMと断言しない。

## D. Cloud終了条件・引継ぎ
Aの重要ケースについて実施/既往証拠/未解決を個別判定し、Cloudで解消可能なblocker/high riskが残るなら具体的理由と次の作業を示す。目安coverage未達や性能目標未達、artifact単位同定限界のみで無限にBatchを追加しない。性能改善の費用対効果と安全性、SBOM残件のリスク・確認根拠を明記。Cloudでの完了可否を実機受入/リリース許可とは分離する。
cloud-completion-assessment.mdを(1)Cloud重要、(2)低優先、(3)環境制約、(4)実機/ローカル、(5)ユーザー権利/署名/配布、(6)ChatGPT選手事実/反映に分類して更新。local-codex-handover.mdのAPI24、代表OS/画面サイズ/font scale/TalkBack、起動/scroll/frame/GC/peak RAM、同期応答、offline/background/resume、backup/restore、旧版更新の受入条件と手順を必要範囲で具体化。現時点ではローカル移行しない。Cloud作業が終了可能かを根拠付きで提案し、最終判定はChatGPT/ユーザー。

## E. 検証と記録
対象テスト→レビュー→最終回帰。C#全件/coverage（revision11候補あり）、Python全件、revision11 Python/C# validator、同条件Release性能ハーネス、Android Debug/Release、NuGet直接/間接脆弱性、APK manifest/権限/API/ABI/署名/サイズ/hash/notice、diff check。全件テストとcoverageを重複実行しない。基準409 C#、26 Python+7 subtests、warning/error0、APK32,588,202 bytes、Cloud Debug証明書（配布不可）。未実施を成功扱いしない。
docs/phase0/batch-14.md、coverage-batch-14.md（重要分岐の証拠表を含む）、performance-batch-14.md/json/csvとbaseline、apk-artifact-license-batch-14.mdとSBOM CSV（必要範囲）、cloud-completion-assessment.md、local-codex-handover.md、現行仕様、レビュー台帳・残件記録を更新。変更なしの資料は参照し無用な複製を避ける。実際の仕様と提案・制約を区別。秘密/鍵/個人データ/APK/候補player-dataはcommitしない。

## F. Git・報告
本指示をユーザーが渡した場合、開始SHAを祖先とするcodex-work/batch-14への通常commit/pushのみ許可。同名branchがあれば履歴保護。main、過去branch、codex-instructions、選手データbranch変更、force push、merge、PR、release、GitHub Actions起動、APK外部送信禁止。workflow等でpushがActions起動を招く場合は保留し報告。git diff --check、staged check、push後remote SHA一致、main/選手データbranch不変、clean確認。
日本語で重点異常系ごとの検証結果と保全証拠、修正、テスト/coverage、性能前後と未達/悪化、SBOM確認範囲、build/APK、分類別残件とCloud完了可否、SHA/push、モデル確認可否を報告。完了後停止。ローカル移行/main統合は独断で実施しない。

# OneRugbyNavi2 Batch 18 継続指示 改訂2 — GPT-6.1 Terra・軽 / Superpowers 全体監査

2026-12-04
監査対象固定SHA: codex-work/batch-17 / 6daf044a439bb0de7ba98b09372bed34c3d02e0d
継続開始SHA: codex-work/batch-18 / 129780a998d5a227c718277052417df6794aa6b2
作業・保存: codex-work/batch-18（同一branchの通常fast-forward更新）
従来指示書: codex-instructions / 73b0078cb4012979d46d2dc02bb37cf307090622 / docs/codex/batch-18.md
main基準: ef71554180084bbbecc5575c14581e7a434b8f1c
選手データ候補（読取専用）: player-data-review/2026-12-02 / 55949e0b6ac47d35fecfc2286908eed0f1d4d57c (revision 11)

## 0. 優先指示
ユーザー訂正によりメインモデルはGPT-6.1 Terra、推論強度「軽」。従来指示書のGPT-6.2 Terra指定は誤りなので本改訂で置き換える。モデル・推論強度はUIで設定して開始。環境通知では前回GPT-6.1 Terraであった。推論強度は未確認。実行環境で確認不能な情報は断定しない。指定できないことが判明した場合に無断変更しない。Superpowersを引き続き実使用する。独立レビュアーの実行時も指定モデル・軽を設定可能な範囲で守り、実際の設定の確認可否を区別する。
本指示は前回指示書を置き換えるのではなく、モデル・継続方法・保存方法の改訂である。前回指示書の全監査範囲、判断基準、実装・テスト・設定・配信データ変更禁止、Superpowers使用条件は維持する。相違箇所は本改訂が優先。レビュー専用。修正や正式公開を独断実施しない。

## 1. 途中成果を引き継ぐ（初期化・やり直し禁止）
前回は全368ファイル中、実読完了0、途中6、未確認362。2件の条件付き候補C01/C02。Superpowersのusing-superpowers、requesting-code-review、receiving-code-review、systematic-debugging、verification-before-completionを読み込み、独立担当1名の一部指摘を照合。doctor exit0。全suite/validator/analyzer/NuGet/R01〜R08再確認未実施。終了理由は前回記録からは特定できないので、憶測で決めつけない。
次を既存成果として実際に読み、追記更新する。履歴を消さない。
- docs/phase0/batch-18.md
- docs/phase0/full-review-batch-18.md
- docs/phase0/file-review-ledger-batch-18.csv
- docs/phase0/review-verification-batch-18.md
固定対象SHAの全368 tracked blobと台帳のpath/blob SHAを照合する（ChatGPTが前回368行・対象path欠落なし・状態6/362を確認済み）。監査文書自身の追加は監査対象分母に含めない。重複や誤分類を訂正する場合は理由・履歴を記録。台帳を未確認に戻したり、再生成で前回結果を消したりしない。
開始時にstatus/branch/HEAD/remotes/ユーザー指示/存在するAGENTS.md/指示書SHA/workflowを確認。今回の開始SHAを祖先とする最新remote HEADに継続する。既にこの指示でチェックポイントが追加済みなら、最新の監査資料を引き継ぐ。同名branchを作り直さない。想定外の製品差分・競合・他者変更がある場合は破棄せず報告。
本指示の「継続開始SHA」は初回再開の基準であり、再開のたびにそこまでresetする指示ではない。

## 2. 実行方式：小さな完結単位を連続処理する
前回のように広い範囲を部分確認するだけで終了しないため、まず1ファイル/1連続した関連ファイル群を最後まで読み、その範囲のレビューを確定して台帳へ記録する。検索/grep、outline、抜粋、別担当の概要だけで実読完了としない。長いソースは行範囲で連続して読み、未読部分を残さず、実読した行範囲・呼出元/先を記録する。全体読了前に途中の行を完了扱いしない。
目安として自作コード/テスト/設定などは1チェックポイントあたり10〜20ファイルまたは約3,000〜5,000行。非常に長いファイルは一つのチェックポイントで扱ってよい。画像/フォント/大規模JSON/バイナリ等は種類別にまとまった機械検証を用い、各ファイルに根拠を記録。ファイル数目標のため内容の確認を浅くしない。この数値は作業単位であり、1セッション全体の上限ではない。時間/文脈/利用量が許す限り次の単位へ進む。各単位で台帳と指摘一覧、実施記録を更新し、git diff --check、対象範囲の検査、通常commitを行う。セッション終了/制限に備えて完了済みcheckpointを適宜pushし、remote SHAを確認する。中断時は次回開始ファイル・未読行範囲・未検証項目を必ず記録する。進捗報告だけして実際の監査を後回しにしない。
一件の候補の原因調査や独立レビュアーの待機で全体棚卸しが止まらないよう、候補と根拠を保存し次へ進む。ただし重大な安全性/データ損失リスクが疑われる場合は優先度を上げる。対象テストや全suiteは各単位で重複実行せず、必要な候補検証と最後の検証段階で実施。既存の成功記録を今回の実績に混同しない。

## 3. 実施順序（全368ファイルを必ず網羅）
以下の順で進める。実際の台帳を基準にファイルを割り当て、全件を対象とする。フォルダ名だけで機械的に完了扱いしない。関連ファイルは先行して読んでよいが、二重計上しない。
A. データ保全・同期の最重要領域：前回の途中6ファイル（LeagueOneDatabase.cs、PlayerCatalogDistributionService.cs、ScheduleFetcher.cs、ScheduleSqliteRepository.cs、MainPage.xaml.cs、PlayersPage.cs）を実読完了させる。Infrastructure全16ファイル、関連Core・保存/同期/配信テストとの呼出・仕様照合を進める。C01/C02およびR01〜R08の関連箇所を記録。
B. Core全33ファイル、残りInfrastructure、ドメイン契約、season/category/ID/日時・得点・検索・選手モデル・データ品質・信頼境界。テストとの対応を確認。
C. ルート35ファイルのうち未確認の全アプリコード/XAML/設定等、全画面・ナビゲーション・ライフサイクル・async/cancel・UI/UX・アクセシビリティ、UIと永続化の統合。端末未確認の事項を分離。
D. Platforms全20ファイル、Properties1ファイル、Resources77ファイル。Android/他platform設定、manifest、backup/restore、権限、intent、画像/フォント/同梱資産・seed・manifest・build action・参照関係、配布制約。Android以外のplatformは現行配布対象との関係を調べ、適用外とする場合も理由を記す。画像・バイナリは目的に合う検査、全バイトの意味的実読は主張しない。
E. tests全42ファイル、tools全21ファイル、solution/project/SDK/依存/build・生成/検証スクリプト、実テスト経路・assertion・fixture・境界・異常・再現性、危険な操作、APK由来。A/B/Cで読了したファイルは同じledgerを使用。
F. docs全93ファイル、player-data全30ファイル、残りルートの全追跡ファイル。仕様・履歴・指示/実績の区別、実装との不整合、旧資料の扱い、schema/manifest/shard/hash/参照・出典/カテゴリ/配信の機械検証。個別選手の事実調査・画像権利の法的結論は今回の範囲外で別担当。
G. 横断監査：A〜Fで確認した入口→データ取得→検証→保存→画面→再起動/復元を追跡し、API/信頼境界・UI競合・DB保全・全例外経路・代替処理・仕様整合を確認。全R01〜R08の再確認、指摘統合、根拠照合、最終検証と判定を行う。

対象のフォルダ内訳（固定SHAの実測）: ルート35 / Core33 / Infrastructure16 / Platforms20 / Properties1 / Resources77 / docs93 / player-data30 / tests42 / tools21 = 368。
内訳参考: C#120、XAML6、Python14、shell7、csproj5、Markdown77、JSON41、PNG62、その他35。機械的な拡張子別計数と監査状態は区別する。全自作コード/テスト/設定/文書は実読、データ/画像/バイナリは適切な機械/構造検証とし、各pathの実施状態を根拠付きで管理する。

## 4. Superpowersを引き続き使用
前回の実使用記録は保存し、再開セッションで利用可能性を確認する。using-superpowersで適用手順を選び、requesting-code-reviewで明確な担当範囲の独立レビューを行い、receiving-code-reviewで主担当が指摘と完了範囲を照合。systematic-debuggingで候補を実証・原因調査し、verification-before-completionを各checkpointと最終判定に適用する。既存インストール版の実際のskill指示に従う。独立担当には固定SHA、ファイル/行範囲、確認観点を渡し、実読範囲・証拠付き指摘・未確認を返させる。主担当もレビューの成立条件を確認する。独立担当に丸投げして全体完了としない。必要以上の独立担当起動・重複読込を避ける。担当が利用不能/モデル設定不能なら独立未実施を明記し、主担当レビューを進める（plugin自体が利用不能の場合は前回指示どおり報告して停止）。単なる待機でセッションを使い切らない。使用skill、担当数、確認可能な版/モデル設定、読了範囲、実行証拠を記録。

## 5. C01/C02・既往指摘の扱い
C01: ScheduleSqliteRepositoryのfixture保存キー（公式ID/コード/日時・チーム等）とScheduleFetcherの曖昧一致・重複保持、DB UNIQUE/PRIMARY KEY制約を入口から照合。異なる試合が同一保存キーとなる現実的条件を調べ、隔離SQLiteと合成fixtureで再現を試みる。実データ発生有無、transaction全体と各カテゴリの影響、旧snapshot/観戦予定保持を区別。再現結果と安全な最小修正案・受入条件を記録する。公式IDの推測生成、曖昧な試合の勝手な統合/消去を修正案としない。
C02: active/previous保護・32MiB cache budget・1世代16MiB・新shard取得/eviction/activation/cleanupを照合。現行候補revision11の実際のshard総量と将来上限の条件を分離。3世代互いに異なる合成fixtureで実際の容量拒否・旧世代保持・retry回復可能性を確認可能な範囲で試験。上限内の通常世代更新が成立するか、容量拒否が意図した安全制約か設計欠陥かを区別。データ損失を確認していないのでそう報告しない。安全性を損なう容量上限撤廃や保護shard強制削除を提案しない。
R01〜R08は前回指示書3.Gの補足条件も含め再確認。R02のprevious実在、R04のtransaction途中取消、R07のmtime同値/逆転、R05の離脱復帰を重点にする。候補の重大度・再現結果を確定するまで暫定表示。新規findingsは重複/false positiveを整理し証拠と修正案を記載する。製品/テストの恒久修正は今回禁止。再現用fixtureや一時テストは隔離環境のみ。

## 6. 検証・完了条件
前回doctor成功は履歴として保持し、再開環境の固定SDK/workload/doctorを必要に応じ確認する。全ファイル監査と候補確認後、既存C#全suite（revision11候補を検証専用入力、基準431/0/0）、Python全suite（基準26）、revision11 Python/C# validator、analyzer、NuGet直接/間接脆弱性検査を原則一度実施。製品コード不変なのでBatch17 clean build/APK証拠は既往証拠として参照し、今回ビルド実施とは扱わない。疑義に応じ限定ビルドを行う。全coverage/性能ハーネス/完全SBOMの反復は不要。実機/Emulator/端末UI/TalkBack/正式署名・権利は別工程。
ledgerの固定対象368 pathとblob SHA、状態別合計を検算。未確認/途中/根拠のない適用外が残る間は全体監査未完了。機械検証済み・実読済み・根拠付き適用外は別集計し、全ファイル確認完了と「全ファイル実読」を混同しない。候補ごとの実証/静的根拠/条件付き/未確認、R01〜R08、境界横断監査、新規検証の成功/失敗/未実施を明記。最終判定(a) Cloud修正要 (b) Local移行可・残件あり (c) 監査未完了。Cloudでの修正要否は重大度と証拠に基づく。レビュー後の製品修正やローカル移行を独断で開始しない。

## 7. 成果物・チェックポイント・Git
前回の4監査資料を継続更新し、変更履歴と旧SHA/証拠を保持する。必要に応じ docs/phase0/batch-18-checkpoints.md（段階、checkpoint commit、実読/機械/適用外/途中/未確認数、担当、次の対象、制約）を新規作成する。次回再開時に前回成果を読み直すだけで作業が進む形にする。今回に限りBatch18の既存監査資料更新を許可し、それ以外の既存ファイルは変更禁止。再現用一時コード/ログ/実ユーザーデータ/秘密/鍵/APK/候補player-data/plugin本体・設定はcommitしない。
ユーザーが本指示を渡した場合、codex-work/batch-18の最新HEADから監査資料のみを通常commit/pushして継続することを許可。開始SHAと監査対象SHAを区別し、main、Batch17以前、local branch、codex-instructions、選手データbranchは変更しない。force push/resetによる履歴破壊、merge、PR、release、GitHub Actions起動、外部送信禁止。workflow等でpushがActions起動を招く場合は保留。作業ツリーclean、diff check、監査資料のみの差分、remote SHA一致を確認する。
日本語で今回の増分と累積（実読/機械/適用外/途中/未確認、合計368）、完了領域、C01/C02と新規指摘、Superpowers/モデル確認可否、検証の実施/未実施、次の再開位置、commit/remote SHA、最終判定を報告する。制限により未完了の場合は完了済み単位を保存して停止し、次回同じ指示書から継続可能とする。全体完了まで台帳を引き継ぎ、監査完了承認をChatGPTに求める。ローカル移行は保留する。

# OneRugbyNavi2 Batch 18 — Superpowersによるローカル移行前の全体独立監査

2026-12-04
開始: codex-work/batch-17 / 6daf044a439bb0de7ba98b09372bed34c3d02e0d
作業・保存: codex-work/batch-18
main基準: ef71554180084bbbecc5575c14581e7a434b8f1c
選手データ候補（読取専用）: player-data-review/2026-12-02 / 55949e0b6ac47d35fecfc2286908eed0f1d4d57c (revision 11)

## 0. 目的・権限・モデル
ユーザーはローカル移行前に、GPT-6.2 Terra・推論強度「軽」およびSuperpowersを使用した、現行リポジトリ全体の徹底レビューを明示要求した。今回は差分限定レビューではなく、Batch 1〜17を経た最終実装全体の独立監査とする。既往の承認・全431テスト成功を理由に欠陥がないと仮定しない。過去の指摘の再発、未レビュー範囲、修正同士の相互作用も調べる。利用量を抑える従来方針は無駄な重複処理にのみ適用し、監査対象の省略理由にしない。
今回の明示指定により従来のGPT-6 Luna・軽およびモデル上限の例外としてGPT-6.2 Terra・軽を使用する。UI側で指定モデル・推論強度を選択して開始すること。実行環境から設定を取得できない場合は確認不能と明記し、選択・遵守を推測で断定しない。選択できないことが判明した場合は無断で別モデル/推論強度へ変更しない。Superpowersの独立レビュアーを使う場合も、同じ指定モデル・軽であることを設定可能な範囲で確認し、必要最小限の独立レビュアーに限定する。指定を保てない場合は無断で高額モデルや別モデルへ切替えない。実際の利用数・モデル確認可否を報告する。独立レビュアーと自己レビューは区別する。
レビュー専用Batch。製品コード・テストコード・設定・依存・同梱データ・配信データ・既存文書は変更しない。修正候補や再現用fixtureは隔離された一時領域で作成可能（製品に反映・commitしない）。既存テスト・静的解析・隔離環境の安全な検証を許可する。最終成果は監査文書と台帳のみ。発見事項は別の修正指示で対応する。重大な問題でも独断修正しない。

## 1. Superpowersの実使用と監査計画
公式プラグイン Superpowers（https://github.com/obra/superpowers 、公式Codex marketplace）をCloud Codexセッションで有効にした状態で開始。インストール済み/有効化状態、利用可能なskill、版情報（取得可能ならversion/commit）を確認する。単に名前を記載したりREADMEを読んだりしただけでは使用と扱わない。セッション内の実際のskill呼出し/読み込み方法で、インストール済みskillの指示に従う。
- using-superpowers: 開始時に使用可能なskillと適用順を確認。
- requesting-code-review: 全体監査の独立レビュアーに、対象SHA・全体仕様・担当範囲・確認項目を渡す。差分だけを見て終えない。reviewer templateを参照し、Critical/Important/Minor等の判定と具体的証拠を求める。
- receiving-code-review: 指摘を鵜呑みにせず主担当がソース・呼出関係・テスト・仕様で照合し、成立/不成立/条件付き/未確認に分類。レビュー工程のみなので修正を実行せず、修正案と受入条件を記録する。
- systematic-debugging: 欠陥候補・テスト失敗・複数層にまたがる問題の原因調査に使用。推測だけの指摘を避ける。
- verification-before-completion: 最新の証拠でレビュー完了、範囲、実行した検証、差分を照合。未確認を成功扱いしない。
- その他、現行インストール版で適切な計画・検証skillがあれば、レビュー専用の制約内で使用する。名称・手順が版により異なる場合は実際に読み込んだskillを報告。実装・merge・PR・releaseを求めるskill手順はユーザー制約に従い実施しない。
SuperpowersがCloud環境で利用不能なら、その原因（plugin未導入、無効、未公開、skill呼出不能等）と確認方法を報告して停止する。非公式forkの導入、未確認のスクリプト実行、無断インストール、外部サービスへのコード転送、単なる手動チェックリストでの代替完了は禁止。プラグイン自体は使用できても独立subagentが利用できない/指定モデルを保てない場合は、主担当がreviewer checklistで監査し、独立レビュアー未実施と明記して結果を出す。独立レビュー済みと称さない。実行したskill名・適用した手順・証拠（利用可能な範囲で起動記録/版/担当範囲）を残す。

## 2. 全ファイルの棚卸しと監査範囲の保証
開始時にAGENTS.md等の指示、git status/branch/HEAD/remotes、既存変更、指示書固定SHA、対象branch、workflowを確認。旧local-01-r2.mdは今回実行しない。Batch1〜17のレビュー台帳、file-inventory-batch-11.csv、current-specification.md、batch-17.md、coverage-batch-17.md、apk-artifact-license-batch-17.md、cloud-completion-assessment.md、local-codex-handover.md、選手データ管理資料を参照する。
git ls-files / git ls-tree等で固定HEADの全追跡ファイルを列挙し、分類・件数・パスの監査台帳を作成。過去のファイル一覧との差分、追加/変更/削除/移動、未レビュー候補を照合。すべての自作ソース、C#/XAML、Android native/config/resource XML、テスト・fixture作成コード、Python/shell等のツール、project/solution/lock/SDK/workload/build設定、文書・データschema/manifest/validatorを実際に読む。長いファイルを冒頭や検索ヒットだけでレビュー済みにしない。自動生成/バイナリ/画像/フォント/大規模データは、種類・出自・schema・hash/サイズ・参照関係・配布/検証手順に適した確認を行い、全バイトの意味的レビューをしたとは言わない。個々の選手の事実調査や画像の法的許諾は別担当であり、今回の対象はデータ品質・構造・検証・生成/更新手順とする。
全ファイルのledgerには path、blob SHA（可能なら）、分類、review方法、担当、状態（実読完了/機械検証/適用外/未確認/途中）、確認観点、finding IDまたは問題未検出、証拠/未確認理由を記載。重複カウントしない。ファイル総数と内訳を集計し、未確認数を明記。全ファイル確認が終わっていない場合に全体監査完了と称さない。作業中断時も実施済みledger・未確認リストを保存できる範囲で残し、未完了を報告。
監査は領域別に分割するが、最後に依存関係・入口から出口までのデータフロー・境界横断レビューを行う。既存資料は判断材料として再利用し、実装との不整合を再確認。過去の全レビューの単純な再掲を成果としない。

## 3. 必須レビュー領域
A. アーキテクチャ・ライフサイクル
Core/Infrastructure/UI/DI/Androidの責務、起動と初期化、ページ/ナビゲーション・戻る・タブ・多重操作、画面表示中と非表示時、app background/resume、process再生成、スレッド/dispatcher、イベント解除、Task/async void/fire-and-forget、例外観測、CancellationToken・世代・timeout、static状態・DI lifetime・dispose・競合・deadlock、初期化失敗からの復帰を入口と呼出先で確認。

B. 日程・試合情報・チーム
公式ページfetch/HTML parser・season検出/自動年度切替・Division/大会区分、公式ID・安定キー・曖昧照合・重複、得点/終了/延期/中止/未定、日時/JST、部分成功/全失敗/正常空データ、保存済み日程の保持と表示ラベル/最終成功時刻、season切替と並行refresh、公式リンク、チーム名称変更・年度別所属・ロゴfallbackを確認。2026固定ロジックと未来/過去季の扱い、公式構造変更時の挙動も区別。

C. DB・永続化・プライバシー
leagueone.db seed/version/schema/必須列/論理/物理検証・atomic replace/backup/restore・中断/再起動・mtime/世代保持・破損・容量/低ストレージ・権限・WAL/SHM/active reader/SQLite接続。schedule-user-v1.dbの日程cache/観戦予定の同居、schema migration・legacy移行・transaction/rollback/idempotency・重複・timestamp・cache削除対象・seat/note/favorite/attended/season-ticket保存・同時更新・空/NULL/文字数/削除済みキー・部分更新・failure message。Preferences、AppData/Cacheの保全、backup/data extraction除外、ログ/例外/PII、Android旧版更新・署名差異と保存データ保護。実ユーザー端末・実ユーザーデータは扱わない。

D. 選手データ配信・検索
v1/v2 fallback・未公開/404・v2既導入状態、revision rollback・同revision異内容、schema/version/manifest/hash/UTF8/byteLength/総容量/最大選手数・path/URI/redirect・HTTP制約・不正JSON/深さ/重複・出典/カテゴリ/所属/旧シーズン整合、shard cache保護/予算・並列/dedup/期限/取消・active/previous atomic世代切替/marker/cleanup・partial failure・破損回復・再起動・cache envelopeエスケープ/書込読込上限・性能。検索index、表記揺れ・所属履歴/学校/区分、絞り込み・順序・0件・取消/離脱復帰・更新と検索の競合。候補revision11はread-only検証専用、1,451人/27チーム。正式データ編集・公開を禁止。

E. セキュリティ・通信・画像
全外部入力/信頼境界を一覧化。固定URL/許可scheme/host/port/userinfo/redirect/最終URI、TLS/certificate、HTTP status/timeout/size/stream/UTF8/JSON/HTML、過大入力・画像signature/dimensions/decoder/キャッシュ・path traversal/ファイル名/削除対象/アクセス制御、SQLパラメータ、WebViewナビゲーション/外部ブラウザ、Android intent/exported/permissions/cleartext/backup、機密情報/ログ/依存脆弱性を確認。バイパスする代替経路を全呼出元で確認。実サイトへの過大アクセス、攻撃的ネットワーク試験は行わない。

F. UI/UX・アクセシビリティ・性能
全画面のデータ状態（初回/空/失敗/オフライン/部分成功/更新中）、操作の一貫性、日程/選手/チーム/観戦予定/お気に入り/ランキング/設定/詳細、戻る/連打/スクロール/誤操作、semantic label/hint/読み上げ順、文字拡大/画面サイズ/ダークモード/色コントラスト、コレクション仮想化/大量行/同期UI thread負荷、メモリ割当/キャッシュ/GC/リソース寿命、I/OとDB/JSON処理・同期/非同期を確認。静的レビューと実機未確認を区別。見た目の好みだけの指摘や測定なしの性能断定は避ける。

G. テスト・検証品質
全テストコードをレビューし、assertionの妥当性、期待値の独立性、実際に対象経路を通るか、正常/異常/境界/競合・再試行・rollback・データ保全、fixtureの現実性、mock/fakeで検証できない範囲、タイミング依存/flaky、テスト間共有状態、skip/条件付きcandidate/coverageの分母、誤った成功判定、テストと製品schema/仕様のずれを確認。カバレッジ数値を上げることは今回の目的外。
特にR01〜R08を再確認。R02のprevious実在時の上限超過保全、R04のtransaction途中取消と最新snapshot、R07のmtime同値/逆転と復元候補選択を追加の重点項目とする。R04は実画面未確認、R05は画面復帰/背景更新競合、R06は実SQLite schema/versionと旧版互換、R01は全画像経路の検証迂回有無。必要なら安全な隔離一時fixtureで再現するが、既存テストを上書き/弱体化せず、テストファイルもcommitしない。

H. ビルド・配布・依存・ツール・文書
.NET11/MAUI11/global.json/SDK/workload/JDK/API37/Build Tools37、csproj/solution/restore/lock/trimming/AOT/ABI/permissions、APK出力先、clean buildとソース→linked DLL→assembly store→APKの証拠、署名/ID/versionCode/upgrade、過去成果物誤参照・parallel publish無診断exit1、scriptsのエラー処理/終了コード/環境再現性・危険な削除/ログ/秘密、package license/NOTICE/SBOM既知の未同定、画像権利、Python生成/検証・配信branch/データ管理、全管理文書と現行コードの整合を確認。既往APK/依存証拠の有効性を評価し、同一ソースの完全SBOM再調査・新たな署名/配布は不要。過去の実績を今回再実行した結果に混同しない。

## 4. 検証・判定基準
固定環境の有効化とdoctorを確認。既存の安全な手順のみ使用。必要な場合は隔離clean worktreeで既存C#全suite（revision11候補を検証専用入力、431成功/skip0を比較基準）、Python全suite（26成功を比較基準）、revision11 Python/C# validator、analyzer、NuGet直接/間接脆弱性検査を1回ずつ実行し証拠を記録。実行不能項目は理由を記す。全suiteとcoverageの重複実行は不要。製品コード不変なのでBatch17のclean build/APK証拠は既往実績として参照可能。ビルド経路に疑義がある場合のみ必要な対象ビルド/clean single-node publishを安全な隔離環境で追加検証。実機/Emulator/KVM/Android filesystem/電源断/画面/TalkBack/実通信/正式署名/権利等は未確認のまま区分。ネットワーク・環境・モデル・plugin制約を推測で埋めない。
指摘は一件ごとにID、重大度P0/Critical・P1/High・P2/Medium・P3/Low、分類、ファイルパス/行範囲と固定SHA、コード証拠、再現条件/呼出経路、期待仕様と実際、影響範囲、根本原因、再現結果（実証/静的根拠/条件付き/未確認）、最小修正案、必要テスト/受入条件、Cloud修正可/ローカル必須/ユーザー判断を記録。再現不能な潜在リスクを確定障害と誇張しない。false positiveを別記し根拠を残す。重複指摘は統合。R01〜R08の既存指摘について再発/未解決の証拠がなければ新規指摘に数えない。ユーザーが判断できるよう重大度と修正優先を分ける。
最終判定は (a) Cloudで修正が必要、(b) Local移行可・残件あり、(c) 監査未完了 のいずれか。全範囲の確認状況、重大な未解決リスク、実機受入条件に基づく。単にテストが通ること・指摘件数がゼロ・coverage目標で判定しない。

## 5. 成果物・Git・停止
新規 docs/phase0/batch-18.md（実施概要・モデル/plugin/skill・証拠・判定）、docs/phase0/full-review-batch-18.md（重大度順の詳細指摘、領域横断・既往指摘再確認・不成立/残件）、docs/phase0/file-review-ledger-batch-18.csv（全ファイル監査台帳）、docs/phase0/review-verification-batch-18.md（検証コマンド・exit code/件数・限界・独立レビュアー実績）を作成する。必要な監査資料は新規文書として追加可能。既存ファイルの修正は行わない。秘密、鍵、実ユーザーデータ、APK、候補player-data、巨大ログ、plugin本体・設定をcommitしない。
ユーザーが本指示を渡した場合、開始SHAを祖先とするcodex-work/batch-18への監査資料のみの通常commit/pushを許可。同名branchが存在する場合は履歴を保護。main、過去作業branch、local branch、codex-instructions、選手データbranchの変更、force push、merge、PR、release、GitHub Actions起動、外部送信は禁止。workflow等でpushがActions起動を招く場合は保留。既存作業を削除/上書きしない。git diff --check、staged check、開始SHAと最終SHAの差分が新規監査資料だけであること、push後remote SHA一致、main/過去branch/候補branch不変、cleanを確認。
日本語で、1)モデル/推論強度確認可否、2)Superpowers実使用・版・適用skill・独立レビュアー実績、3)対象SHA/全ファイル内訳・レビュー済み数・未確認数、4)重大度別指摘件数と要約/根拠/推奨修正、5)R01〜R08再確認、6)テスト/analyzer等実施結果、7)既往証拠と新規証拠の区別、8)実機・環境・法務等残件、9)Cloud修正の要否/Local移行可否、10)成果物のパス・commit/remote SHAを報告して停止。今回の承認まではLocalへ移行しない。追加修正・次Batch・main統合はChatGPT/ユーザーの判断後とする。

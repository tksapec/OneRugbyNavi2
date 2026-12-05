# OneRugbyNavi2 Local 01 改訂3 — Batch20完了後のローカル統合検証・実機受入準備
2026-12-05
Cloud完了基準: codex-work/batch-20 / 4086ad91ff2d02b17c60303ada746d1eefc635ca
保存: codex-work/local-01
main基準: ef71554180084bbbecc5575c14581e7a434b8f1c
選手データ候補（読取専用）: player-data-review/2026-12-02 / 55949e0b6ac47d35fecfc2286908eed0f1d4d57c (revision 11)

## 0. 方針・権限
ChatGPTはBatch20のC18〜C21修正コード・検証記録を重点再レビューし、Cloud工程終了とローカル移行を承認した。旧local-01.md/local-01-r2.mdは履歴として保持し、今回の指示を優先する。Cloud全体監査を反復せず、ローカルでの再現性確認・実行可能な検証・安全な端末試験準備を一括で進める。個々の確認項目で中間承認を要求せず、独立して実施可能な作業をすべて進める。重大な仕様判断、既存環境変更、端末インストール/データ操作等の明示承認が必要な場合は当該箇所を保留し、他の作業を続ける。製品コード・依存・設定・データの変更は本工程では許可しない。具体的不具合が再現した場合は原因・影響・再現手順・最小修正案・必要な検証をまとめる。最終的な製品修正は別承認。実機install、既存アプリ上書き、端末設定変更、正式配布、main統合、選手データ正式反映も別承認。
原則GPT-6 Luna・推論強度「低」（Low/軽）。明示指示がない限りモデル/推論強度を変更しない。設定確認不能は明記。Superpowersを適用し、using-superpowers、writing-plans、systematic-debugging、verification-before-completion、必要に応じusing-git-worktrees/requesting-code-review/receiving-code-reviewを実際に使う。今回の独立レビューは確認結果・差分・安全計画に必要な範囲に限定。無用な全面監査や多数のレビュアー起動をしない。plugin利用不能の場合は理由を明記し、無断導入せず、独立して可能な環境調査・安全な検証を続ける。実使用したskill、モデル確認可否、未確認事項を報告する。
開始時にAGENTS.md（存在する場合）、ユーザー指示、実作業ディレクトリ、git status/branch/HEAD/remotes、未コミット・未追跡変更、workflowを確認。既存作業の破棄・reset --hard・git clean・強制checkout/force pushは禁止。必要なら新規の隔離worktreeを用意。指示書branchは参照専用、merge禁止。
参照: docs/phase0/batch-20.md、coverage-batch-20.md、apk-artifact-license-batch-20.md、local-codex-handover.md、cloud-completion-assessment.md、current-specification.md、Batch19記録と必要な既往テスト、tools/cloud/README.md、global.json。古いLocal指示のR02 previous実在検証はC21、R07 mtime逆転はC03でCloud実施済み。旧指示のまま重複試験を追加しない。Cloud用Linux shell手順をWindows等へそのまま適用しない。

## 1. ローカル環境診断と固定ソース確認
OS/CPU/arch/空き容量/Git/.NET SDK 11.0.100/workload set11.0.100.1/MAUI Android11.0.0（packageは現行csproj）/JDK17/Android API37/Build Tools37.0.0/ADB/apksigner/apkanalyzer/aapt/Emulator/仮想化、Python/依存を確認。実際のpath・versionとCloudとの差を必要範囲で記録。既存SDK/IDE/JDK/Android SDK/環境変数/証明書/ライセンスを無断で変更しない。導入が必要なら公式手順と固定版、影響、必要な承認を一括提示。TFM/SDKを勝手に下げない。既存環境で実行可能なテストを優先。
対象固定SHAから新規worktree等を使用し、既存成果物を流用しない。Batch19→20の製品/test変更は10 C#ファイル。coverage記録に従い、当該10ファイルのソート済みUTF-8相対path、NUL、raw bytes、NULを連結したaggregate SHA-256を確認（記録値 0f84fff2986ea37c49d426cdd5412172a063e70932e13aecd7674785e5376f09）。改行変換の影響を区別し、Git blobのraw bytesで照合可能ならそうする。値不一致は原因調査し、検証対象を取り違えない。記録値を推測で変更しない。

## 2. ローカル統合検証と検証用APK
固定環境が揃えば、restore、C#全suite（Cloud基準464成功/0失敗/0skip）、Python全suite（29成功）、revision11候補v2 Python/C# validator（1451選手/27チーム）、analyzer、NuGet直接/間接脆弱性確認を実施。候補は指定SHAの読取専用一時パスで検証専用に使用し、製品へコピー/公開しない。候補入手不能/skipは明記。既存v1 validatorの代表歴出典不足2件（Hunter Paisami、Grant Williams）は既知データ残件。実行結果を照合し、新規エラーを区別する。選手の事実や出典を無断変更しない。Cloud coverage参考値合算85.4/70.1%、Core93.0/77.7%、Infrastructure80.7/63.5%（行/分岐）。数値目標の追求・全性能ハーネス反復・完全SBOM再調査は不要。
隔離clean worktreeでDebug build、single-node Release publish。過去の無診断MSBuild/linker終了・旧artifact誤参照を踏まえ、-m:1 -nodeReuse:false -p:UseSharedCompilation=false と適切な詳細ログを使用。失敗時は実ログ・環境差・終了コードを調査し、再試行の根因未特定は明示。成功後、実際の新APKのhash/size、versioned copy一致、app/Core/InfrastructureのRelease/afterlink DLL・assembly-store manifest・APK内の両ABI payloadの由来を確認。Cloud最終APK 32,600,490 bytes、SHA-256 22f75551903355101a3ce48dc8e8798d616f86ba50bb0f5887e0f55a8c67ee0d は比較基準。ローカル証明書/ツール差によるhash相違はあり得るため同一hashを必須にしない。application ID com.tksapec.onerugbynavi2、version1.0.0/10000、min API24、target/compile API37、arm64-v8a/x86_64、merged permissions INTERNET/ACCESS_NETWORK_STATE/app-scoped DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION、LICENSES.txt（26,425 bytes、SHA-256 146eda24abf115f7839547c6f23737cb8e4e5421c2593e42bd713ee29bf8467c）、Debug署名と証明書fingerprintを記録。正式署名鍵の探索/利用/生成、versionCode変更、配布は禁止。ローカル出力pathはユーザーが参照できる実在pathとして報告、APKはGitに含めない。
既存のCloud実施記録と今回実行した検証を区別。実行できない場合は理由・次に必要な操作をまとめる。修正不要な箇所の再設計を行わない。

## 3. ローカル特有の補足検証
隔離fixtureのみで、実行可能な範囲の環境差・データ保全を重点確認する。新規テストが必要なら一時領域に置き、既存製品/test treeを変更せず、再現手順を記録する。R04のtransaction途中取消/rollback、OSアクセス拒否/ファイルロック/active reader等はWindows等で安全に実証できる場合に限り実施。Cloudで未実施の条件と実端末固有条件を区別。WAL/SHMを持つ実ユーザーDBを対象にしない。強制電源断・実データ消去などは禁止。実機でしか確認できないものは次工程へ。
C18は保存済み予定と日程候補の同一性、旧画面での解除防止、5カテゴリの既存回帰を確認。実UI受入項目として、保存済みplanがある状態で候補が複数に変わった場合の追加/解除ボタン、画面復帰中のDB確認、保存予定の明示編集/解除と通常試合詳細の区別を追加。C20の初回ロード/更新中の離脱・再表示、hidden success/failure、検索・ボタン状態の確認も受入表に含める。実UIでの問題を未確認のまま解消済みとしない。

## 4. 端末調査・受入試験の準備
ADB/Emulatorの利用可能性を非侵襲的に調査。必要な範囲で既存接続端末のOS/API/ABI/画面dp/density/font scale、対象アプリの存在/versionCode/署名互換性を確認する。ユーザーの許可なく端末を操作・設定変更しない。端末ID/アカウント/個人データの取得・出力・commitを避ける。Android 7/API24は64-bit対応端末/Emulatorが必要。32bit端末対応を保証しない。API24と現行Android代表機、画面大小、font scale 1.0/1.3/1.5を計画。
既存アプリのある端末に上書きする前に、検証対象APK・署名・versionCode・旧APK・データ保全を確認する計画を作る。Cloud Debug証明書SHA-256 9d840b5d4d2bac5e53a315284aef5200187a46711ff7dcd80f432ffbe0e0cb51 とローカル/旧版の署名は一致するとは限らない。異なる場合はuninstallで回避しない。日常利用端末と隔離試験端末を区別し、合成seat/note/favorite/attendanceを使う。leagueone.dbはseed由来参照DB、schedule-user-v1.dbは日程cache/観戦予定が同じファイルの別テーブル。後者の全体削除は観戦予定を失わせる。Android backup除外があるためOS backupだけに依存しない。
本指示ではADB install/uninstall、pm clear、上書き、端末データの抽出/変更、factory reset、USB debugging/仮想端末設定の変更、障害注入を許可しない。対象端末とAPK hash/署名/既存状態、必要な操作、保全・復元方法、検証計画を一括で提示し、別の明示承認後に実施する。実行可能な環境診断・PC上の検証を止めて待つ必要はない。

## 5. 実機受入計画（次回一括実施できる形）
docs/phase0/local-codex-handover.mdのBatch20追記を中心に、各caseの前提・操作・期待結果・証拠・優先度・自動/手動区分を具体化する。
- 最優先: C18観戦予定追加/解除/明示編集/古い画面/DB読込失敗/同code別対戦/全5カテゴリ、seat/note/attended/season-ticket/更新時刻保全。正常DB、エラー時の保持、旧版移行。
- C20選手初回ロード/更新、画面離脱/復帰、二重操作、遅延/成功/失敗、v2 unavailable時の許可されたv1 fallback、検索・絞込み・状態表示。C19/C21のキャッシュ復旧は合成データを使う隔離環境のみ。
- 日程season変更/連続更新/部分失敗/全失敗/オフライン/復帰、R01/C08ロゴfallback・破損cache再取得、ホーム/チーム/試合詳細/ランキング/設定/お気に入り、初回/空/失敗状態、背景/復帰/プロセス再生成。
- 旧版更新、SQLite migration、日程cache削除と観戦予定保持、WAL/active reader/OS kill/backup/restore。破壊的試験は専用の隔離環境で別承認。電源断が再現不能なら未確認。
- API24/現行OS、画面幅、font scale、TalkBack、フォーカス/読み上げ順/タップ領域、文字切れ、テーマ、操作性。
- 冷/温起動、日程表示、検索応答、scroll/frame/jank、peak RAM/GC、同期中UI応答。同端末・同条件で複数回測定し、未測定を成功としない。累積allocationとpeak RAMを区別。正式署名、配布権利、候補選手データ正式反映は別工程。
実機実行は今回の権限外。準備段階で自動化可能な項目と人が操作する項目を明確化し、次の1回の指示で実機検証を大きく進められるようにする。

## 6. 記録・Git・終了
docs/phase0/local-01.mdに固定対象SHA・環境/差異・実行コマンド/exit code/件数/失敗理由・APK実在pathとhash/署名/由来・補足検証・端末候補・必要な導入/承認事項・次の受入case一覧をまとめる。必要に応じ新規の実機受入表を追加。既存Cloud記録は履歴保持。本工程は環境診断・ローカル検証・実機準備であり、実機受入/正式リリース完了と称しない。
ユーザーが本指示を渡した場合、Batch20固定SHAを祖先とするcodex-work/local-01への検証資料のみの通常commit/pushを許可。同名branchが存在する場合は既存履歴/作業を保護。main、Cloud作業branch、codex-instructions、選手データbranchを変更しない。force push、merge、PR、release、GitHub Actions起動、外部送信禁止。workflowでpushがActions起動を招く場合は保留。秘密/鍵/PII/端末シリアル/実ユーザーデータ/APK/候補player-data/巨大ログ/plugin本体をcommitしない。diff check、staged check、製品/test tree不変、remote SHA一致、保護branch不変、cleanを確認。
日本語で結果を報告し停止する。実機へのインストール、端末データ操作、製品修正、main統合、正式配布を独断で開始しない。

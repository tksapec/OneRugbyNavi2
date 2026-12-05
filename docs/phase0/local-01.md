# Local 01 — ローカル検証・実機受入準備

実施日: 2026-12-05 (JST)
指示書: `docs/codex/local-01-r3.md` @ `ff47394cebafc2086af6326fa307fa676e23ac4b`
対象開始: `codex-work/batch-20` @ `4086ad91ff2d02b17c60303ada746d1eefc635ca`
作業branch: `codex-work/local-01`
main基準: `ef71554180084bbbecc5575c14581e7a434b8f1c`

## 実施範囲・判定

**判定: ローカル検証は一部完了、端末受入準備資料を作成。実機受入・APK生成は未完了。** 製品/test/config/player-dataは変更せず、検証記録だけを作成した。開始SHAはBatch20記録と一致し、このcommitはmain基準SHAの祖先である。

GPT-6 Luna / Lowを使用するよう指定されたが、実行環境から実効モデル名・推論強度を確認する機能がなく、実使用を独立検証できない。設定が上限に適合したことも断定しない。Superpowersの`using-superpowers`、`writing-plans`、`using-git-worktrees`、`systematic-debugging`、`verification-before-completion`、`requesting-code-review`、`receiving-code-review`を確認・適用。code-review skillの独立レビュアー起動は実施していない。変更は証跡文書のみで、機能コード差分がないためレビュー範囲は指示書、証跡、範囲制約、Git差分の自己レビュー。独立レビューなし。

## 環境診断

- OS: Windows 10.0.26300 x64。C:空き約25.8 GiB。
- Git worktree: `C:\Users\e1399\source\repos\tksapec\OneRugbyNavi2-local-01`、branch `codex-work/local-01`。
- .NET: SDK 8.0.412/9.0.313のみ。固定 `global.json` 要求11.0.100、workload set 11.0.100.1は不在。実行時dotnet host 10.0.12。
- Java: `JAVA_HOME`はMicrosoft JDK 17.0.16.8。PATH先頭はOracle Java 8だった。検証プロセス内のみPATH先頭に既存JDK 17を指定し、SDK Managerの読取に使用。永続環境変数は変更していない。
- Android SDK: `C:\Users\e1399\AppData\Local\Android\Sdk`。platforms 35/36/36.1、build-tools 34/35/36のみ。API24と37.0.0、emulatorは不在。ADBはPATH上の`C:\platform-tools\adb.exe` v33.0.3、SDK内platform-toolsは36.0.0。`adb devices -l`は空 (daemon起動のみ、端末操作なし)。`apkanalyzer.bat`はcmdline-tools/latestに存在。SDK managerでインストール一覧を読取確認。SDK/IDE/JDKは変更していない。
- Python 3.11.7。jsonschema packageは未導入だが、下記Python tests/validatorsは追加依存なしで実行可能。
- Emulator/仮想化は実機確認できず。Android SDK emulator package不在。

## 実行した検証

各実行はbranch HEAD `4086ad91ff2d02b17c60303ada746d1eefc635ca`。

| 確認 | 実行・結果 |
|---|---|
| Python suite | `python -m unittest discover -s tests -p 'test_*.py' -v` → 29 tests、成功29/失敗0 (exit 0)。 |
| 同梱v2 validator | `python tools/validate_player_data_v2.py player-data/manifest.json` → exit 1。team 123 shard `c9c50f...6f09` の宣言byte sizeとraw content不一致。製品データを修正していない。 |
| v1 catalog validator | `python tools/validate_player_catalog.py` → exit 1、players 1,446 / teams 27 / sources 7,492、既知representativeHistory source attribution不足2件 (Hunter Paisami, Grant Williams)、warning 0。Cloud記録上Batch18開始時からの既知課題。 |
| revision 11 candidate v2 | 指定read-only branch `player-data-review/2026-12-02` @ `55949e0b6ac47d35fecfc2286908eed0f1d4d57c`を一時領域`%LOCALAPPDATA%\\Temp\\onerugby-local01-candidate`へgit archive展開し検証。exit 1、team 123 shard。宣言150,082 bytes / SHA-256 `da70dc9f5a70b3a7cb8cc832f106382eda7f44d74ffc8b73b2dadfaae444a6f5`、取得raw bytes 150,083 bytes / SHA-256 `e07cdbd3ad13722cb6d972a1b6454cfd7786c79cd5f3e8adb7f7713cc4189167`。candidate/製品データは変更せず。 |
| Git whitespace | `git diff --check` → 問題なし。 |

### 未実施の検証

- C#全suite (Cloud baseline 464/0/0)、restore、analyzer、NuGet脆弱性確認、Debug build、Release publish、APK metadata/signature/assembly lineage: 固定.NET 11.0.100/MAUI workload 11/API37/build-tools37が不足。ユーザー指定の固定環境を下げず、導入も行わなかった。
- APK/署名/hash: ローカルAPKを生成していない。Cloud基準APKは`32,600,490 bytes`, SHA-256 `22f75551903355101a3ce48dc8e8798d616f86ba50bb0f5887e0f55a8c67ee0d` (Cloud Debug署名、証明書fingerprint `9d840b5d4d2bac5e53a315284aef5200187a46711ff7dcd80f432ffbe0e0cb51`)。ローカルartifactと混同しない。
- C#ソース集約SHA: Cloud記録値`0f84fff2986ea37c49d426cdd5412172a063e70932e13aecd7674785e5376f09`はBatch19→20検証対象10ファイルの値。固定記録には10ファイルのpath列挙がなく、main→Batch20全C#差分はrename検出106 path / no-renames 137 pathのため、同一対象を復元できず再計算は不成立。10ファイル値を推測・置換しない。
- Windows fixtureのrollback/access denied/lock/active-reader: native C# runtime/toolchain不在。SQLiteを含む対象fixtureを作成・実行できず未実施。実ユーザーDBは対象にしていない。
- 追加独立レビュー・実機UI/TalkBack/WAL/backup/restore/performance: 実施なし。実機受入は指示書どおり別承認後。

## 端末受入計画と次の受入ケース

優先度: P0=データ保全/誤対戦防止、P1=主要画面/復旧、P2=アクセシビリティ・性能。全ケースは専用隔離端末/合成データを使い、操作前後の個人情報を除いた証拠を保存する。

| ID/優先度 | 前提・操作 | 期待結果・証拠 | 区分 |
|---|---|---|---|
| A01 P0 | 合成予定を追加しseat/note/attended/season-ticketを設定。予定一覧と詳細を再表示。 | 4 fieldと更新時刻が維持。画面表示・匿名化Logcat・DB検査記録。 | 手動 + DB確認 |
| A02 P0 | 保存済みplan画面を開いたまま別画面で候補を更新。戻って追加/解除ボタンを確認し、明示編集・解除を実行。 | 古い画面で別対戦を追加/解除しない。保存予定の明示編集/解除だけ成功。画面録画と操作時刻。 | 手動 |
| A03 P0 | 同じmatch codeでhome/awayが異なる別fixtureのみを提示。D1/D2/D3/Replacement/Otherで反復。 | 誤ったfixtureの登録/解除なし、全field保全。合成DBの前後状態。 | 手動 + DB確認 |
| A04 P0 | 専用fixtureでRepository読込失敗を発生させ、通常試合詳細を開く。 | action disabled、保存予定を消去せずエラー状態を表示。匿名化ログ。 | 手動 |
| A05 P0 | schedule-user DBのcache更新/削除を行い、attendance tableのseat/note/attended/season-ticketを照合。 | cacheのみ更新され予定とprivate fieldsが保持。DB backup/hashと前後SQL結果。全体DB削除は禁止。 | 手動 + DB確認 |
| A06 P1 | 選手初回load/refreshを開始。通信遅延中に離脱・復帰、連打、success/failure、offline/recoveryを実施。 | hidden success/failureでUI freezeせず、復帰後list/filter/search/error/button stateが整合。動画と匿名化ログ。 | 手動 |
| A07 P1 | revision v2 unavailableを隔離fixtureで再現。許可された既定v1 fallbackを確認。 | fallback時のデータ源/状態表示が明確、非許可candidateを公開/採用しない。画面・log。 | 手動 |
| A08 P1 | Android API24と現行OSでoffline起動、日程season変更、連続更新、部分/全失敗、network復帰を実施。 | 保存データ保持、エラー通知、retry回復。OS/API、APK hash、匿名化ログ。 | 手動 |
| A09 P1 | R01/C08を隔離cacheで破損画像、logo fallback、再取得失敗/成功を確認。 | fallback表示、壊れたcache再利用なし、再取得後の表示。画面・ログ。 | 手動 |
| A10 P1 | 初回/空/失敗を含めhome/team/match/ranking/settings/favorites各画面を開閉しbackground/foreground/process recreation。 | navigation、状態、戻る、例外表示が整合。動画・匿名化ログ。 | 手動 |
| A11 P1 | 旧版更新とSQLite schema migrationを専用端末で計画・承認後に実施。rollback/backupとbackup exclusionを確認。 | 予定/favorite保持。旧DBと有効backupを保持し、全破壊試験は別承認。 | 手動、事前別承認 |
| A12 P2 | 小/大画面、API24/現行、font scale 1.0/1.3/1.5、TalkBackで主要操作。 | clipping/overlap/tap target/focus/read orderに重大欠落なし。画面条件・動画。 | 手動 |
| A13 P2 | 同一端末・同一条件でcold/warm起動、日程描画、検索、scroll/jank、peak RAM/GC、同期中UI応答を複数回測定。 | 生値・条件・複数回結果を保存。累積allocationとpeak RAMを区別。 | 手動計測 |
| A14 P0 | install/update前に対象APKのhash/署名/version/package、対象端末OS/API/ABI/既存アプリ状態、旧APK/DB保全計画を照合。 | 明示承認まではinstall/overwrite/uninstall/data操作なし。署名差があれば作業停止し安全な隔離端末を用意。 | 手動、事前別承認 |

## 承認待ち・次の作業

1. PC上のbuild/test/APK確認を続けるには、公式固定版.NET SDK 11.0.100、workload set 11.0.100.1/MAUI Android 11.0.0、Android API37/Build Tools37、JDK17を導入または利用可能にする必要がある。今回は既存環境変更の承認なしとして導入していない。candidate不一致もデータ担当へ確認が必要。
2. 実機受入は本記録のAPK hash/署名/端末/旧データ保全計画を確定してから別途指示を受ける。ADB install/update/uninstall、pm clear、端末設定変更、実データ抽出、factory reset、障害注入は未実施。
3. main統合、正式署名、配布、release、player-data採用は本工程の対象外。

## Git / Workflow

製品・test・config・player-data差分なし。変更資料は本ファイルと`docs/phase0/local-01-acceptance.md`の2点。GitHub Actions workflowは開始branchに存在しないことを確認したため、この二資料の通常pushはworkflowを起動しない。Actions、PR、merge、releaseは行っていない。

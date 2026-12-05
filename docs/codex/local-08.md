# Local 08 — 最終APKの残存通常受入・候補統合テスト・リリース準備判定
2026-12-05
開始: codex-work/local-07 / 402568ad7f7bac0dcea0de3ad4ba8a40c52ead23
作業・保存: codex-work/local-08
main基準: ef71554180084bbbecc5575c14581e7a434b8f1c
候補選手データ（読取専用）: player-data-review/2026-12-02 / 55949e0b6ac47d35fecfc2286908eed0f1d4d57c (revision 11)

## 0. 目的・制約
ChatGPTはLocal07の差分（AppShell.xaml.cs、PlayersPage.cs、資料2件）と実機・検証記録を確認。U03は最終APKのMore→観戦予定→詳細→Homeを3回成功、Schedule直接詳細→Home、各tab/Backの確認範囲で承認。全navigationや全A01〜A15の合格ではない。U02は両選手modalのdark表示確認済み、light未確認。C#512成功/0失敗/1skipは候補revision11統合テストの実行条件が不足。今回、残る通常実機受入、skip1件の実行、リリース準備の残件/判定を一括で実施する。新規コード/test/config/data変更、再build/再install、全suite/coverage/性能ハーネスの反復は原則不要。次に必要な判断を一度にまとめ、通常受入の小分けBatchを繰り返さない。具体的な不具合が再現したら根因/影響/修正案を記録。修正は別承認。
原則GPT-6 Luna、推論強度「低」(Low/軽)。明示指定なしに変更しない。Superpowersのusing-superpowers、writing-plans、systematic-debugging、verification-before-completion、必要なreviewを適用し、実効モデル/skill/実行証拠の確認可否を明記。plugin/独立review不可なら安全に可能な作業を継続。資料のみの工程で無用な独立コードレビューは不要。
開始時AGENTS.md（存在時）、作業場所、status/branch/HEAD/remotes、未追跡/未commit、worktree/workflowを確認。隔離worktree、指示書branch読取専用、既存作業の破棄/reset --hard/git clean/force checkout禁止。参照 docs/phase0/local-01-acceptance.md、local-05.md、local-06.md、local-07.md、local-07-acceptance.md、ui-color-guidelines.md、current-specification.md、local-codex-handover.md。
今回のrepo変更は検証・受入・リリース準備資料のみ。製品/test/依存/SDK/version/署名/権限/配信URL/選手データ/manifest/.gitattributes/NOTICE変更なし。main統合/PR/release/正式署名/正式データ公開は別承認。

## 1. C# skip1件の限定実行（実機と独立）
対象 tests/OneRugbyNavi2.Core.Tests/PlayerCatalogDistributionTests.cs L67〜90, L707〜715:
Candidate_player_data_passes_the_production_distribution_validator
CandidatePlayerDataFactAttribute.ManifestEnvironmentVariable = ONERUGBY_PLAYER_DATA_CANDIDATE_MANIFEST
環境変数null/空でSkipする。Local07で未設定となった具体的理由は記録から未確定。Local05では同test含む513成功。
- 固定候補SHAのplayer-data/manifest.jsonと全27shardを既存読取専用展開先から再利用、またはbinary-safeに別の隔離rootへ展開。元candidate branch/既存データを上書きしない。Local01/02のCRLF変換を再発させない。git -c core.autocrlf=false archive --output=...またはraw blobのbyte取得を使い、manifest記載のsize/SHA-256と全shard照合。候補1451選手/27チーム/revision11を維持。必要なPython v2 validatorのみ実行して整合性・source gap/conflictを確認し、旧記録との差を記載。選手の事実確認を機械validator合格と同一視しない。
- .NET SDK11.0.100/workload11.0.100.1のLocal07専用環境を再利用。全dotnet起動前process限定DOTNET_GENERATE_ASPNET_CERTIFICATE=false、DOTNET_ROOT/DOTNET_CLI_HOME/NUGET_PACKAGES等を既存手順どおり。証明書storeとdebug keystoreはread-only事前事後照合、生成/削除/trust/正式鍵探索禁止。既存環境変更なし。
- 変数を同一processで上記manifestの実在absolute pathに設定し、test projectに対して --filter FullyQualifiedName~Candidate_player_data_passes_the_production_distribution_validator を指定。Local07と同一test/Core/Infrastructure sourceであることを確認済みの既存test build出力を再利用可能なら --no-build を使用。出力の由来が不明ならtest projectのみ必要なbuildを行う。Android APKの再生成はしない。1 passed/0 failed/0 skippedが期待値。revision11/1451/27/TeamCatalogFetcher online+cache/registration conflictなしの既存assertを維持。変数の永続変更、test skip解除のためのコード変更、validator緩和禁止。
- 結果をLocal07の512成功と今回の1件成功に区別。両方成功した場合は「同一製品/test基準で513件分の成功証拠が揃った（別実行）」とし「全suiteを今回一括再実行した」と称さない。候補入手不能等は理由を記録。Python29、Debug/Release、analyzer/NuGetはLocal07既往証拠として扱い、今回実施と混同しない。

## 2. 最終APK・実機ゲート
Local07最終APK: bin/Local07Final/OneRugbyNavi2-v1.0.0.apk（Local07 worktree、実在path確認）
32,620,970 bytes / SHA-256 B3658C588AE60378340E34E38B5B331877610CE77D383C429496AA609767DA2F
com.tksapec.onerugbynavi2 / 1.0.0 / 10000 / min24 target37 compile37 / arm64-v8a,x86_64 / debug signer SHA-256 9a1d8803e3cbb684d32692f2a246a9f8d63f17350855c405e63f56c736bfe8bc
LICENSES.txt 26425 bytes / SHA-256 146eda24abf115f7839547c6f23737cb8e4e5421c2593e42bd713ee29bf8467c（既往記録）。
ユーザーの明示した前回同一端末user0のインストール済みAPKだけを通常UI/合成データ操作対象とする。APK hash/sizeとinstalled base照合、API/ABI/端末匿名条件を確認。不一致・未接続・端末lockなら再installやlock回避をせず当該実機項目保留。ユーザー本人がunlock/USB debugging承認/テーマ/font scale/TalkBack/オフライン切替を行う。端末設定の自動変更、他profile操作、実データ抽出/変更、DB直接操作、uninstall/pm clear/cache削除、強制停止/故障注入、追加SDK/Emulator無断導入、外部共有/購入/カレンダー確定禁止。必要な手動操作を一つの順序付きチェックリストにまとめ、端末設定はユーザー自身が元に戻す。未確認は未確認のまま記録。候補test等の独立作業を設定待ちで止めない。

## 3. 残る通常実機受入（既往成功を無意味に反復しない）
- U02/A12最優先: lightへユーザーが切替後、最終APKのPlayerFilters/PlayerDetail modal上部bar、閉じる操作、本文/カード/ボタン、選択・警告状態の色を確認。Home/Schedule/Teams/Players/More/試合詳細/観戦予定の主要画面を代表確認。dark実績はLocal07。同じAPKでテーマ切替前後・再表示を確認、切替に追従すること。設定可能なら拡大文字1.3/1.5、TalkBackを一括確認し、年月日折返し、長いチーム名/選手タイトル、タップ領域、focus/read orderを確認。操作不能なら元設定へ戻す手順を本人へ案内。人物固有情報/端末個人情報を含む画像は保存しない。既往証拠と今回実測を区別。
- U03/A02/A10: Local07 traceはcancel直後のGoToAsync再入を観測したがstack読取はNullReferenceException、Task.Yieldは元イベント完了の厳密な同期保証ではない。既往More→plan detail→Home 3回成功は維持。残りの代表経路としてHome起点の予定→詳細→Home/Schedule、More起点→Schedule（遷移先自身の以前の詳細が表示される記録あり）、同一tab再選択、連続tab操作、通常Back、選手modal/ランキング/情報から復帰を確認。選択タブと実本文が別sectionで不一致ならHigh、選択先自身の既存stackが保持される場合は期待する操作仕様との違いを区別して記録。明示root操作でrootが表示されるか、戻るで正しい所属へ戻るかを確認。単なるstack保持を誤動作と断定せず、追加修正を独断で実装しない。例外の有無は可能な範囲のアプリ限定ログで確認。再現時は不具合経路を記録し安全な操作のみ続行。
- A01/A05: 既存予定と衝突しない合成予定1件のみ。seat/note/attended/season-ticketを設定、画面再表示、通常アプリ終了/再起動、通常日程更新の前後で保持を確認。PIDが同一ならprocess recreationと扱わない。日程cache削除/強制停止/DB比較は禁止。終了時は自分の合成予定のみUI解除、既存お気に入り/予定を維持。既往の合成試験を今回の実測と区別。
- A06〜A09: 選手検索/絞込/詳細、更新中離脱復帰・二重操作（過大通信なし）、ユーザー手動offline/online切替が可能なら既存データ保持・正しい通信失敗通知・復帰後の確認、日程フィルタ/更新/ロゴ。v2配信未公開と旧v1拒否は既往仕様上の正しい案内であり、今回データ公開で解消しない。v2更新成功、導入後404/rollback、破損cache/fault条件は隔離環境または公開後の試験として残す。ロゴ27解決test・実機の既往表示は証拠を再利用。
- A13: 同一端末/同APKで通常操作を使う簡易計測（起動、日程表示、検索応答、可能なRAM/scrollなど、各3回程度、実際の計測方法・数値・条件を記録）。無理な性能比較、強制停止、端末設定変更、外部ツール追加は不要。warm/cold/PID、peak RAMと累積allocationを区別。測定不能は理由を記録。
- A03の5カテゴリ同code別対戦、A04 Repository failure、A05 cache-only削除前後DB比較、A07 v2導入後、A09破損cache、A11旧版更新/migration/backup/restore、A15 WAL/active reader/rollback/power-loss、API24等は通常端末で無理に再現しない。既存自動testの具体的証拠を参照して未実機確認を明記。実機検証が本当に必要か、合成隔離環境/別承認が必要か、リリース前必須かを理由付きで分類。未実施をPASSにしない。追加の全監査・全試験反復を提案しない。

## 4. リリース準備の残件を集約（実行/公開ではなく計画）
正式配信先player-data branchの存在とmain v1 manifest/catalogの状態を読取確認。候補revision11固定SHAを正式配信の候補として扱い、内容を変更しない。Local05記録のv2 404/旧v1 2026-11-22 vs 同梱2026-12-01、既知v1代表歴出典不足2件、候補validator合格と個別事実/出典の妥当性・再配布権の確認の違いを明確化。候補配信時に必要なmanifest/shard raw bytes/immutable path/rollback防止/HTTPS配信URL/既存cacheの更新確認、配信後検証と失敗時の安全な回復手順をまとめる。公開候補の事実確認・正式配信承認は別工程。mainへの統合前差分の範囲、保護branch、テストと受入の根拠、debug署名から正式署名への更新互換性（署名不一致時既存アプリ削除を安易に推奨しない）、配布権/NOTICE、正式versionの決定事項を整理。正式署名鍵の探索/生成/共有/利用禁止。正式データ、branch、main、配布状態は変更しない。最終リリースゲートを「確認済み」「残存リスク/未確認」「明示承認待ち」に分類し、必要な次回作業をできるだけ1工程にまとめる。現状でリリース可能と断定しない。

## 5. 記録・Git・終了
docs/phase0/local-08.md、local-08-acceptance.md、必要に応じrelease-readiness-local-08.mdを追加。対象SHA/APK hash、実施/既往/未実施、U01〜U04・A01〜A15の累積、skip testの実行exit/count、端末条件/実測/残件、重大度、リリース準備の確認/承認事項を記録。画像/動画/生ログはGit外、個人情報/端末serial/鍵/実データ/APK/SDK/候補/巨大ログをcommitしない。
ユーザーが本指示を渡した場合、固定開始SHAを祖先とするcodex-work/local-08への資料のみの通常commit/pushを許可。同名branchがあれば履歴保護。main/Cloud/Local01〜07/codex-instructions/候補/配信branchを変更しない。force push/merge/PR/release/GitHub Actions起動/外部送信禁止。workflowでpush起動なら保留。git diff --check、製品/test/config/data blob不変、remote SHA一致、保護branch不変、cleanを確認。
日本語で1件test、今回の実機確認、既往確認、未確認・リリースblocking、必要な判断をまとめて報告し停止。light未実施のまま全theme合格としない。追加Batch/修正/build/install/選手正式公開/main統合/正式配布を独断で開始しない。

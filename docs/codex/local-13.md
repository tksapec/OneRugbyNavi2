# Local 13 — 統合候補確定・実機結果記録・運用引継ぎ
2026-12-06 JST
開始: codex-work/local-12 / 5d819c9e589648bc5de10b6b8dabbc6e28c4a7e9
作業・保存: codex-work/local-13
main基準（読取専用）: ef71554180084bbbecc5575c14581e7a434b8f1c
正式配信（読取専用）: player-data / e8af3cf1eff1c8ce66538f4b62bcbbac655eed56
候補原本（読取専用）: player-data-review/2026-12-02 / 55949e0b6ac47d35fecfc2286908eed0f1d4d57c

> Superpowersのwriting-plans、executing-plans、verification-before-completionを適用する。統合実行は別の明示承認を必要とする。既存worktree/branchを保持する。

## 0. 目的・範囲
Local12の手動確認でユーザーが以下5項目の合格を報告した:
- その他タブへの復帰
- ランキング・アプリ情報からの復帰
- 戻るボタンの動作
- 選手データの更新
- 既存の観戦予定・お気に入りの維持
その他: なし。
この報告を最終Local12 APKのユーザー実測として正式記録し、U07と選手更新の通常受入を承認する。ユーザーは画面画像、具体的な選手件数、全チームの確認方法、個別遷移の反復回数等を報告していないため、追加の観察値を捏造しない。指示時に1451人を確認条件としたことと、ユーザーが更新項目に合格を報告したことを区別。U06保持詳細の解除後表示はLocal11で確認不能、今回の5項目では別途確認されていない。全A01〜A15の合格を意味しない。既存Low残件、アクセシビリティ、API24、隔離障害/DB移行/backup/restore等は既往証拠と未実測を区別。追加の全面監査、UIAutomator再試行、無目的な全test/build/installは不要。
原則GPT-6 Luna、推論強度「低」(Low/軽)。明示許可なしに変更しない。Superpowersの関連手順、実効モデル確認可否を記録。資料のみのため独立製品コードレビューは新規実施不要。統合前の差分・資料レビューは行う。既存指示AGENTS.md（存在時）、status/HEAD/remotes、未commit/未追跡、worktree、workflowを確認。隔離worktree、既存作業保護。指示書branchは参照専用。
今回の変更許可は受入・仕様・運用・統合準備の文書のみ。製品/test/config/依存/SDK/DB schema/識別キー/version/署名/権限/選手データ/manifest/URL/画像資産は変更しない。main統合、PR、公開設定変更、正式署名、release、追加配信、Actions起動、branch/worktree削除は実施しない。新たな不具合/機密混入/統合阻害があれば根拠と対処案を報告し、独断で修正・削除しない。

## 1. 手動受入結果・仕様を確定
参照 docs/phase0/local-12.md、local-12-acceptance.md、local-11.md、local-11-acceptance.md、local-10.md、release-readiness-local-10.md、local-01-acceptance.md、current-specification.md。
Local12の元実施記録・当時の未確認記述は履歴として保ち、ユーザー報告の日付、対象SHA/最終APK SHA、5項目合格/不合格0/報告外未確認を追補または新規local-13受入記録に明示する。Codex直接実測とは区別する。A01〜A15の累積表は過去各証拠を参照し、U03/U05/U06/U07の最新状態と未確認を分ける。過去の受入を全件完了扱いしない。
current-specification.mdの現行情報を更新する。Local05〜12の日付/配色、ロゴ解決、試合詳細の観戦予定再読込、More root復帰、子画面の戻る導線、配信状況の変更など、実装と検証範囲に一致する要点のみ。2026-12-02時点の記録は当時の状態として残し、現行v2配信済みと区別。実機未確認の機能を保証しない。

## 2. 統合対象の確認（実際のmain変更は禁止）
ChatGPTがGitHubで確認した時点: main ef71554180084bbbecc5575c14581e7a434b8f1c、Local12 5d819c9e589648bc5de10b6b8dabbc6e28c4a7e9、compare ahead78/behind0、merge-baseはmain、変更299ファイル。これは履歴上fast-forward可能な状態であり、branch rule/権限の許可を保証しない。
- 最新remoteを読取確認し、固定開始SHAとmainの祖先関係、差分の追加/変更/削除の集計、変更範囲のカテゴリを記録。mainが変化していたら統合計画を保留。不要なrebase/merge/checkoutは行わない。
- 最終treeを対象に、製品/Core/Infrastructure、tests、tools、仕様/保守資料、Resources/Raw、画像等の意図した内容を確認。既知の同梱seed DB（Resources/Raw/leagueone_seed.db）は製品資産でありユーザーDBではない。APK/bin/obj/SDK/ユーザーDB/WAL/個人識別情報/秘密/鍵/大容量ログ/キャプチャの誤commitがないか、パスと必要な内容を限定検査。既存選手情報は本来の製品データであり無断変更対象ではない。秘密を出力しない。過去公開履歴に残る識別情報は未解決として保持し、通常commitの匿名化と履歴除去を混同しない。公開repoへのfast-forwardには全祖先履歴が含まれることを明示。履歴書換え、過去branch削除、visibility変更、Temp削除制約回避禁止。
- 今回資料の差分が製品build入力/test/data/configを変えないことを確認。既存のfinal APKを使う場合は生成元の製品入力treeとの一致を示す。Local12の過去ビルド結果とLocal13の資料commitを区別。docs更新に伴うテスト/ビルド入力の影響が疑われる場合だけ必要な検証を提案し、製品変更はしない。
- 統合手順案: 次の明示承認後にのみ、承認済みmain SHAとLocal13 final SHAを再確認、git merge --ff-only相当、通常fast-forward push（または既存branch ruleで必要なPR手順）、remote SHA/製品tree/配信branchの維持確認。今回は実行しない。workflow/branch rulesを読取確認し、起動・保護回避をしない。統合後のテスト/ビルドは入力同一性で既往結果を利用できる場合と、実際の変更や署名/version変更で再検証が必要な場合を区別。rollbackは通常のrevert/新commit等の安全な案のみ提示し、forceや履歴削除を実行しない。

## 3. APK管理・検証証拠
Local12の記録: C#551/0/0、focused50、Python29、analyzer exit0/workspace warning1、4 project脆弱性該当0、clean Debug/Release成功。既往結果であり今回再実行と書かない。実機user0への導入、installed hash一致、ユーザー5項目合格を対応づける。
最終Local12 APK: 32,625,066 bytes、SHA-256 e48960fdf0939518f822d1f663cd23edba3957a935668bfd58c28e6b7c839146、com.tksapec.onerugbynavi2、1.0.0/10000、min24 target/compile37、arm64-v8a/x86_64、debug署名。Local12 worktreeの既存Release出力とversioned copyの実在/size/hash/署名を読取確認。存在しない場合は未確認とし再生成しない。LICENSES/backup除外/両ABI assembly-storeの既往記録を参照。検証済みAPKの所在と識別方法、将来の再現ビルド手順（既存専用SDK/JDK、全dotnet起動前DOTNET_GENERATE_ASPNET_CERTIFICATE=false、process限定環境、single-node publish、署名/hash照合）を簡潔に整理する。APKをGitへcommit、外部転送、GitHub Releaseへのupload、ユーザー指定のない場所へ移動/上書きしない。端末接続・UI取得・再install・DB/cache操作・設定変更不要。
用途を個人利用の検証版と一般公開配布に分ける。debug署名検証APKを正式配布用と呼ばない。正式署名への変更は既存debug installに上書きできない可能性、観戦予定のbackup除外と移行時データ保全に注意。鍵の探索/生成/利用、署名変更/version変更、アンインストールやデータ消去を無断実施しない。正式版を作る場合のversionCode方針、署名継続性、再検証、配布権確認の判断事項を示す。用途が未確定なら明記し、一般配布を前提に進めない。

## 4. 選手データ運用引継ぎ
既存 docs/player-data-maintenance.md と tools/update_player_data_v2.py、tools/validate_player_data_v2.py、.gitattributes を確認し、手順の重複文書を乱立させず、既存維持文書を現在の配信状態に更新する。
公開先はplayer-data / e8af3cf1eff1c8ce66538f4b62bcbbac655eed56、公開manifest URL https://raw.githubusercontent.com/tksapec/OneRugbyNavi2/player-data/player-data/manifest.json 。revision11、2026-27、1451人、27チーム/27shard、合計3289186 bytes、manifest既往SHA-256 3921d57e6bf2936278e983bd9a976c7e7253b4de8d249809b11a39b1d1f2ec87。原本候補固定SHAとmanifest/参照shard Git blob一致の公開時証拠を参照し、現在branch HEADとraw manifestを読取確認。必要な同一性確認に限る。全validatorやintegrationの再実行、全選手の再調査は不要。ユーザーのLocal12通常更新合格を記録。公開済みデータと作業branchの初期v2 revision1/同梱v1 1446人を混同しない。v1残り2 source claim、revision11未確認category70人（公式1381/1451）、個別事実/権利未確認を記載し、未確認を推測で補完しない。
次回のデータ更新はChatGPT/ユーザー担当、Codexはクライアント/変換・検証ツール保守。公開済みHEADを起点に、公式リーグ/チーム/協会等の情報を優先し対象選手/季/出典を特定、永続playerId、season別category、所属/代表歴、未確認/競合維持、差分と出典の確認。既存update_player_data_v2.pyで別rootへドラフト、全manifest/参照shardのbytes/hash/count/schema/重複/legacy/source gate、必要な統合test。CRLF変換防止、revisionを12以降の単調増加、同revision変更不可、SHA名の不変shard、最新HEADに対する原子的commit/ref比較更新、明示依頼/承認後の公開、raw GETで検証、通常アプリ更新。異常時は有効な旧世代を保持し、復旧版もrevisionを上げる。アプリの再build・Actionsは通常データ更新に不要。実データ変更、revision12作成、再公開、権利承認の推測は今回禁止。公開権利と公式情報の確認は引き続き管理項目。

## 5. 成果物・完了
docs/phase0/local-13.md、local-13-acceptance.md、release-readiness-local-13.mdを作成し、current-specification.md、docs/player-data-maintenance.mdを必要最小限更新。統合候補SHA/対象tree、既往検証とユーザー報告、残存リスクの重要度/影響/代替証拠/受容要否、正式配布前に必要な承認、main統合手順案、既存APKの確認結果を整理。追加の資料を目的なく増やさない。
git diff --check、staged差分、製品/test/config/data/assets blob不変、個人情報・不要ファイル混入なしの確認範囲を記録。今回のユーザー指示で固定base子孫のcodex-work/local-13へ資料のみ通常commit/pushを許可。同名branch存在なら既存変更保護。main/Cloud/Local01〜12/候補/正式配信/指示書branchは不変。workflowがpushで起動するなら保留。force push/PR/merge/release/Actions/外部共有/削除禁止。remote SHA一致、clean、保護branch不変を確認。
日本語で統合準備の可否、5項目合格の記録、残る未確認、APK再利用可否、mainの最新SHAと統合候補SHA、用途別署名/配布条件、データ更新運用、実施/未実施検証、Superpowers/モデルを報告して停止。mainへの統合、正式署名、完成版の新規ビルドは別途ユーザーの明示承認を待つ。重大な問題がない限り新規改善Batchを提案しない。

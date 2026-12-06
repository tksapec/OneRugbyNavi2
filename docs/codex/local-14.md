# Local 14 — 検証済み最終treeのmain統合・完成APK確定
2026-12-06 JST
統合元（読取専用）: codex-work/local-13 / 28a10bac457a3fb9f978994340666f0c6c7893bb
main統合前基準: ef71554180084bbbecc5575c14581e7a434b8f1c
隔離統合用branch: codex-work/local-14
製品build基準: 36d2b6069dc82ceadf6b29f069aae2ca85e63cb9
Local12最終: 5d819c9e589648bc5de10b6b8dabbc6e28c4a7e9
正式配信（読取専用）: player-data / e8af3cf1eff1c8ce66538f4b62bcbbac655eed56
候補原本（読取専用）: player-data-review/2026-12-02 / 55949e0b6ac47d35fecfc2286908eed0f1d4d57c

## 0. 目的・明示承認・範囲
ChatGPTがLocal13の資料6ファイル差分、受入追補、統合準備、保守手順を確認。main→Local13は83 ahead/0 behind、300 files、merge baseはmain。Local12製品build commitからLocal13はdocsのみ8ファイル差分。Local12 C#551/0/0、Python29、Debug/Release、APK署名/hash/installed一致、Local13既存APK署名検証、ユーザー5項目合格の既往証拠を採用する。全suite/ビルド/再インストール/実機操作/選手データの再調査は繰り返さない。コードやbuild入力が変化した場合は保留。
公開repoの過去作業履歴に端末等の識別情報が残る問題を考慮し、今回の推奨方式はmainを唯一の親とするsquash統合commitを作る方式。Local13と完全に同一のtreeを、過去作業branchの83 commitsをmainの新規祖先に加えず反映する。既存公開履歴・branchを削除/書換えない。これは履歴のプライバシー問題の解決ではない。既存のmainの履歴に対する保証でもない。公開作業branchが既に存在することを記録。fast-forwardで全作業履歴を取り込む方式は別の明示選択がある場合のみ。
本指示書の実行は、ユーザーの実行メッセージが「squash方式によるmainへのソース統合を許可する」「過去公開履歴の残存と未確認事項を別管理とする」「一般配布/正式署名は許可しない」と明示している場合に限る。この許可がないときはmainへのpushや新規統合commitを実行せず、統合承認待ちと報告。mainへのソース統合と一般配布承認は別。個人利用向け現APKの確定は正式署名リリースではない。U06保持詳細の実機確認、U05全27 team/全route、A01〜A15の未確認、旧版移行/backup等、個別データ事実/権利、一般配布用署名を合格/承認へ繰り上げない。
原則GPT-6 Luna / 推論強度「低」(Low/軽)。Superpowersのusing-git-worktrees、finishing-a-development-branch、executing-plans、verification-before-completion等を適用。今回は既往の同一build/test入力証拠を利用するソース統合であり、無目的な全suite再実行やworktree削除を行わない。実効モデル確認可否を記録。製品/test/config/data/assets変更、version/署名変更、公開設定変更、正式配信変更、GitHub Actions起動、PR、release/upload、branch/worktree削除、force/rebase/reset/履歴書換えは禁止。ユーザーの未commitや既存作業を保護。

## 1. 統合前ゲート（変更前）
- AGENTS.md（存在時）、git status、branch/HEAD/remotes、worktree、既存差分を確認。origin fetchはread-only取得に限定。origin main、Local13、Local12、player-data、候補、codex-instructions、Cloud等の参照先を確認。mainが固定SHAから進んだ、Local13が固定SHAと不一致、配信が変化した場合は上書きせず保留・報告。固定baseに対して新規隔離worktreeとcodex-work/local-14を作る。同名branch存在時は勝手に上書きしない。
- mainとLocal13のmerge-base/ancestor/83 ahead/0 behindを再確認。ChatGPTの比較で削除6パスは旧root BottomNavigationRoute.cs、LeagueOneDatabase.cs、OfficialRankingUrl.cs、PageCurlDrawable.cs、ScheduleCacheStore.cs、TeamCatalogFetcher.cs。現行移設先/廃止の根拠と参照整合性を限定確認。不要な全面コード監査を行わない。
- Local13 treeとLocal12製品build commitの差分が文書のみであること、製品/テスト/資産/設定/依存/.gitattributesが同一であることを確認。Local13現行treeについて、追跡対象に秘密、個人識別情報、実ユーザーDB、APK/SDK/ログ/画面/XML等が混入していないか、Local13既往限定チェックと差分を照合。実値を報告/公開しない。Resources/Raw/leagueone_seed.dbは意図した同梱seed。旧作業履歴は今回変更しない。新たな機密混入の疑いは停止・報告。GitHub上の公開情報は無断削除しない。
- main branch endpoint、rulesets、classic protection/required checksを使用可能範囲で読取。ChatGPTの確認: rulesets=[]、branches/main protected=false / protection.enabled=false / status checks enforcement off、classic protection GETは403。403を保護無しの根拠にしない。branch metadata上は保護無しでも権限や他規則は保証されない。保護/必須PR/checkが判明またはpush拒否なら回避せず停止。mainと統合候補にworkflowが無く、pushでActionsが起動するものがないことを確認。確認不能な保護情報は記録し、明示承認があり通常pushが許される場合だけ実施。PRやforceは使用しない。

## 2. squash統合の実行（明示承認・ゲート通過後のみ）
- 隔離worktreeのHEADを固定main基準 ef71554180084bbbecc5575c14581e7a434b8f1c とし、既存作業と他branchを触らない。通常 git merge --squash <固定Local13 SHA> 等で統合差分をstaging。競合/未期待差分は保留。コミット前にgit diff --cached --checkを実行し、git write-treeで得たindex tree SHAと git rev-parse <固定Local13 SHA>^{tree} の完全一致を確認。意図しない改行/ファイルmode変更も許さない。追加資料やAPKをこのtreeに足さない。
- 単一の通常commitを作成し、親が固定main 1個だけ、treeが固定Local13と完全一致することを確認。commit messageにLocal13元SHA、Local12 build元SHA、既往検証とユーザー手動受入、正式配布でないことを簡潔に記録。端末/host識別情報を含めない。Local13の祖先83件を新しいmainの祖先にしない。コード変更ゼロの統合であり、検証済みの入力同一性を根拠に新規ビルドを不要とする。
- push直前にremote main/Local13/player-data/ruleset/workflowを再確認。固定mainからの通常fast-forward pushのみ（隔離branchの統合commitをmainへ反映）。通常pushの競合拒否を利用し、force/force-with-leaseで上書きしない。mainのrefが変化した場合は停止。main以外の既存refは変更しない。新規codex-work/local-14 remoteの作成は統合結果保全に必要なら許可するが、既存branchは更新しない。main pushが拒否された場合は再試行を繰り返さず理由と候補SHAを報告。PR作成/保護変更は禁止。
- push後git ls-remote/GitHub APIでmain SHA、parent、tree、候補とのdiff空、全保護ref不変、workflow未起動を確認。過去作業branchをcleanupしない。別の統合commitを繰り返し作らない。

## 3. 完成APK確定（再ビルド/移動/再導入なし）
既存Local12 worktreeの bin/Release/net11.0-android/OneRugbyNavi2-v1.0.0.apk を読取で確認。
- 32,625,066 bytes、SHA-256 e48960fdf0939518f822d1f663cd23edba3957a935668bfd58c28e6b7c839146
- com.tksapec.onerugbynavi2 / 1.0.0 / versionCode10000 / min24 target/compile37 / arm64-v8a,x86_64
- 既存Android debug signer SHA-256 9a1d8803e3cbb684d32692f2a246a9f8d63f17350855c405e63f56c736bfe8bc
Local12/13で署名・hash・製品assembly・backup除外・LICENSES・installed一致確認済み。今回も実在、サイズ、hashを必要最小限で照合。既往検証を今回再実行と称さない。統合treeがLocal13および製品入力がLocal12と完全一致することを根拠に、このAPKを現時点の個人利用向け検証済み完成候補とする。新規build/再署名/正式配布/移動/コピー/端末操作/再install/データ消去は行わない。見つからない/異なる場合は保留し別承認。署名がdebugであること、署名変更が既存installとデータ保全に与える影響を明示。ユーザーだけに既存の実ファイルpathを報告（公開Git資料にはhost usernameを含めない）。APKをGitへ追加しない。

## 4. 最終報告と停止
日本語で、main統合の実施/保留、統合前後SHA、parent/tree、Local13との完全一致、既存branch・player-data不変、既往C#551/Python29/Local12のユーザー5項目合格、今回実施した検証、既存APKのpath/size/SHA/署名、モデル/Superpowers、残存リスクを報告。公開revision11/1451人/27teamは維持、アプリ内更新はユーザー合格報告、画面の件数を捏造しない。U06/ロゴ網羅/隔離実機/正式署名/rights/過去公開履歴の残件を明記。main統合は正式配布を意味しない。追加のdocs commitでmain treeを変えない。新規改善Batchや正式配布工程を独断で開始しない。完了後停止。

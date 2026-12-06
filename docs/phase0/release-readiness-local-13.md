# Local 13 統合候補・APK管理判定

確認日: 2026-12-06 (JST)

## 結論

**資料上はfast-forward可能な統合候補。main統合と一般releaseは未承認・未実施。** mainが現時点のSHAのままならLocal13 branchをmainの子孫として保てる。main branch-protectionは読取権限がなく確認不能であり、merge方法・required checks・権限の可否は統合直前に確認が必要。正式署名、データ/logoの事実・rights、受入残件も残る。

## refと比較

| ref | SHA / 状態 | 用途 |
|---|---|---|
| `origin/main` | `ef71554180084bbbecc5575c14581e7a434b8f1c` | 読取のみ。確認時点で依頼時のmain基準と一致。 |
| `origin/codex-work/local-12` | `5d819c9e589648bc5de10b6b8dabbc6e28c4a7e9` | Local12最終製品候補・APK入力tree。 |
| `origin/codex-instructions` | `bb49fc0f941a5a2ae06f23ba46773207e4d08c65` | Local13指示書branch。参照のみ。 |
| `origin/player-data` | `e8af3cf1eff1c8ce66538f4b62bcbbac655eed56` | 現公開v2データbranch。読取のみ。 |

Local12候補のcompare: `git merge-base(origin/main, Local12) = origin/main`; `origin/main...Local12` = 0 behind / 78 ahead. `git diff --shortstat` = 299 files changed, 22,270 insertions, 1,991 deletions。top-level内訳: docs 117、root 36、Core 37、Infrastructure 18、Platforms 5、player-data 30、Resources 4、tests 37、tools 15。6 pathsが削除statusとして現れるため、将来の統合reviewではrootから各projectへの移設/廃止と参照を差分上で再確認する。

Local12 treeの`player-data/manifest.json`はrevision 1、2026-27、1,446 players、27 teams/27 shards、2,682,998 bytes。一方、公開`player-data` branchはrevision 11、1,451 players、27 teams/27 shards、3,289,186 bytes。この2つのtreeは異なる目的・時点であり、mainへ統合する製品候補の同梱v1 / repo migration candidateと、アプリが読む最新公開データを混同しない。

## 内容・誤混入チェック

- Local12 treeに追跡されたAPK/AAB 0、DB WAL/SHM/journal 0、log/TRX 0。追跡DBは`Resources/Raw/leagueone_seed.db`のみで、仕様上の同梱seed。user DBではない。
- APKはGit追跡外。screenshots/UIAutomator dumpsも追跡外。
- docs/product/tool範囲に対する限定的なprivate-key/tokenパターン検索は一致ファイル0。phase0/maintenance docsに対するserial/profile/host username形式の検索は一致文書0。これは既知の全個人情報を網羅する保証ではない。
- repository visibilityはpublic。Local10/11の記録は過去の公開履歴に識別情報が残る可能性を指摘している。現在treeの匿名化は既往commit/blobを書き換えず、今回も履歴調査/削除/branch書換えは行わない。fast-forwardは全祖先の78 Local12 commitsをmainから到達可能にする。公開履歴の扱いは別途明示判断を要する。
- `main`とLocal12 treeの`.github/workflows` / `.github/actions`は0件。今回Actions起動なし。repository rulesets APIは空配列。Classic branch-protection GETは403 `Resource not accessible by integration`のため、required status checksとmainへのpush/merge権限は未確認として残す。

## Local12 Release APKの管理

既存file: Local12 worktreeの`bin/Release/net11.0-android/OneRugbyNavi2-v1.0.0.apk`。32,625,066 bytes、SHA-256 `e48960fdf0939518f822d1f663cd23edba3957a935668bfd58c28e6b7c839146`。package `com.tksapec.onerugbynavi2`、version 1.0.0/code 10000、min API 24、target/compile API 37、arm64-v8a / x86_64。Android debug signer SHA-256 `9a1d8803e3cbb684d32692f2a246a9f8d63f17350855c405e63f56c736bfe8bc`。

署名検証、permission/backup exclusion、`LICENSES.txt` 26,425 bytes / SHA-256 `146eda24abf115f7839547c6f23737cb8e4e5421c2593e42bd713ee29bf8467c`、3 product assemblies、両ABI assembly-store payloadをLocal12で確認済み。user0 installed base APK hashも同一と記録。release APKはLocal12 worktree内に存在し、versionを含む上記file名とhashで識別できる。Local12 product build commit `36d2b6069dc82ceadf6b29f069aae2ca85e63cb9`からLocal12 final SHAまでのGit差分はdocsのみなので、Local12最終code treeと対応している。

APKは**個人利用のdebug署名検証用**。正式なAndroid配布物ではなく、Git add、GitHub Release/upload、別場所へのcopy/moveは行わない。正式署名へ切り替える際はdebug installへ署名違いで上書きできない可能性、観戦予定DBのbackup exclusion/移行、署名鍵所有・保管、versionCode増分、配布権・帰属表示を先に決める。鍵の探索・生成・使用、uninstall/data clearはこの資料作成では行わない。次回の再現buildは明示承認後、専用SDK/JDKとLocal12記録のprocess-local `DOTNET_GENERATE_ASPNET_CERTIFICATE=false` safeguardsを使う別工程。Local13はAPK再生成・再installなし。

## 受入・公開上の残件

- Local13 user report: 5項目合格 (More復帰、Ranking/Info復帰、戻る、選手更新、既存予定/favorite保持)。操作詳細・更新revision/countなどは未報告であり、A01〜A15全件の合格ではない。[受入表](local-13-acceptance.md)。
- U06保持detailの状態同期はLocal10 code/test済みだが、Local11/12の最終APK保持detail画面では未確認。U05は代表logoの既往確認で、全27 team/routesではない。
- 公開revision 11に未確認category 70件、以前からの2 source-field不足、個別事実/権利/帰属表示の未確認が残る。署名・data/logo rightsを未承認のまま一般配布しない。

## 別承認後の統合案（今回は未実施）

1. 統合前にremote main、Local13 final branch tip、player-data、protection/ruleset、required checksを読み直す。main SHAが`ef71554180084bbbecc5575c14581e7a434b8f1c`から進んでいたらこのfast-forward案を停止して比較を更新する。
2. mainがLocal13 final tipのancestorであること、branch rulesが許すこと、公開履歴リスクと残件が受容されたことを明示確認する。rule APIを読めないまま許可とみなさない。branch ruleがPRを要求する場合は、その時点でPR工程を別途承認して実施する。
3. 明示承認後にのみ`--ff-only`相当でmainを前進し、remote main SHA、統合後のproduct tree、player-data branch不変、Actions起動有無を照合する。reset、rebase、force push、過去branch削除で調整しない。
4. code/product inputがLocal12記録と同じ場合は既往Local12 tests/build/APK evidenceを引用する。product/test/config/dependency/SDK/version/signature/data inputに差があれば、それに応じた別の検証承認を得る。正式署名・一般公開はさらに別の判断。

今回mainへのmerge/push、PR、release、正式署名、player-data変更、GitHub Actions起動は行わない。

# 統合Batch 16 — 最終コミット検証とAPK由来

- 指示書: `codex-instructions:docs/codex/batch-16.md`、commit SHA `6d0a7dadc1c8bda9bccce0958f8154470824a48a`、blob SHA `2c6bb9ad7f744a7e7d97faf77c01cb4e5844c5dc`。参照のみでmergeなし。
- 開始: `codex-work/batch-15` / `6df50195751846a30ce1730723ab238071b88bd5`。検証時の製品/テストソースSHAも同じ。
- 作業: `codex-work/batch-16`。製品・テストソースは変更せず、Cloud環境検証とこの記録のみ追加。

## 環境復旧

初期PATHでは`dotnet`が見えなかったが、固定環境は削除されておらず`/workspace/tooling/dotnet11`等に残っていた。`source tools/cloud/env-maui11.sh`で有効化したところ、`dotnet --version` 11.0.100、workload set 11.0.100.1 / `maui-android` 11.0.0、JDK 17.0.20.1、Android SDK API 37 / Build Tools 37.0.0となり、`doctor-maui11.sh`成功。新規インストール、sudo、Android license変更は不要だった。

## 最終ソースの検証

SHA-256:

- `Infrastructure/OneRugbyNavi2.Infrastructure/LeagueOneDatabase.cs`: `a8b184deaba65a6b05295febc0b16d03e3b1a14018d78147689144d8817730fb`
- `OneRugbyNavi2.csproj`: `6be4aff3ca01b339a8dfc146d32ec137c0f0caf6f70403281e9e2b0bed9f74a4`
- Infrastructure project: `7ee905b56855960ac909d403b8f1a8bae939569928d9f317a85f90af7f89e875`

開始SHAから作った隔離clean worktreeでrestore後に検証し、旧`bin/obj/publish`出力を使わなかった。

- C# coverage付き全suite: **422 passed / 0 failed / 0 skipped**。revision 11 candidate manifestを環境変数で指定し、C# candidate integration testも有効化。Core line/branch 93.0/78.1%、Infrastructure 79.2/61.9%、合算84.6/69.7%。
- Python unittest: 26 passed。revision 11 Python validator: 2026-27、revision 11、1,451 players、27 teams/shardsで成功。
- Android Debug clean build: success、warning 0 / error 0。
- Android Release clean publish: success、warning 0 / error 0。
- `dotnet format analyzers ... --verify-no-changes`: success。
- app/Core/Infrastructure/test各projectの直接・推移的NuGet脆弱性スキャン: vulnerable packageなし。

Release publishは最初の試行がexit 1となり、minimal outputにはInfrastructure DLL出力までしか表示されず診断内容も残らなかった。二度目をnormal verbosityで再実行し完了、warning/error 0。最初の一度限りの終了理由は特定できていないが、再試行は同じclean worktree/固定ツールセットで成功した。

## APK SHA不一致の原因と最終ソース反映

Batch14/15記録の`publish/com.tksapec.onerugbynavi2-Signed.apk`およびversioned APKは32,588,202 bytes、SHA-256 `ae4e519b2b930cad8da94be60da995988864414f60d90a17254a9b94e08178cd`だった。Batch15ソースファイルのmtimeは同日16:38 +0900、該当publish APKは13:14 +0900だった。後者は製品ソースの更新より古く、Batch15の最終ソースから生成された証拠ではない。元worktreeには16:41 +0900に生成された別のRelease `com...-Signed.apk`（31,908,132 bytes、SHA `24719d542798a5055f74b73cd8a1cc9bfa51fbdaa9e820912319f7c52846b4c8`）もあった。したがって両Batch報告で同じSHAを再利用した直接原因は、publish/versionedの古い成果物を検証対象としていたこと。以前のpublish呼出しがその出力を更新しなかった理由は残存ログから断定できない。

Batch15開始SHAから作ったbin/obj空のclean worktreeのRelease publishでは、新APKを生成した。

- Publish Signed APKおよび`OneRugbyNavi2-v1.0.0.apk`: **31,908,132 bytes**、SHA-256 `54b71220cfcf24f86b91adf268b05939233e8ec73238111f45d6861e770b6cbb`。両パスのSHA/sizeは一致。
- `Infrastructure.csproj`をapp csprojがProjectReference。MSBuildログはRelease Infrastructure DLLの生成・app出力へのcopy・app compile時のreferenceを記録。
- Release DLLと`obj/Release/net11.0-android/afterlink/{arm64-v8a,x86_64}/OneRugbyNavi2.Infrastructure.dll`が同じSHA `7dbca6c2e2c4fc696b6012a923fe02ce9e4c5f1d2cbfbdc84fec807643c15a9a`。両ABIのlinked assemblyに`RestoreDatabaseFromBackupIfMissing`、`CreateDatabaseBackup`、`ClearDatabaseConnectionPool`、`ReplacementFileOperations`のmetadata文字列がある。
- Release assembly-store manifestは`OneRugbyNavi2.Infrastructure.dll`を列挙し、assembly data size 91,972 bytesを記録。manifestのassembly-store由来`libassembly-store.so`はAAB base moduleとUniversal APKの両方に収録される。旧APKではarm64 storeが5,348,040 bytes、新APKは5,350,280 bytesで内容hashも異なる。C# assemblyはnative storeへ格納され直接DLLとしてAPK一覧に出ないが、link後DLL・manifest・module・APK内storeの連鎖でソース反映を確認した。
- APK application ID `com.tksapec.onerugbynavi2`、version `1.0.0`/10000、min API 24、target/compile API 37。ABIはarm64-v8a/x86_64のみ。
- permissions: INTERNET、ACCESS_NETWORK_STATE、およびAndroidX dynamic receiver用のアプリ固有permission。Batch14との差分なし。
- apksigner verify成功（v2/v3）、certificate SHA-256 `9d840b5d4d2bac5e53a315284aef5200187a46711ff7dcd80f432ffbe0e0cb51`（Android Debug certificate、配布鍵ではない）。
- APKの`assets/LICENSES.txt`とsource `LICENSES.txt`は各26,425 bytes、SHA-256 `146eda24abf115f7839547c6f23737cb8e4e5421c2593e42bd713ee29bf8467c`で一致。含有lib/Dexの静的範囲は[`apk-artifact-license-batch-16.md`](apk-artifact-license-batch-16.md)。新APKはGitに追加していない。

## Cloud完了判定

最終SHAの全C# suite、clean Debug build、clean Release publishが成功し、製品差分がAPK assembly storeの生成経路へ入った根拠も得た。今回Cloud上で再現可能な未解決不具合はないため、**Cloud内で可能なBatch16検証は完了**と判断する。初回publish試行の無診断exit 1は再現せず、成功したクリーン再実行に置換された結果と併記した。

これはリリース承認ではない。Android API24/代表端末、UI/TalkBack、旧版upgrade/backup/restore、active reader/WAL、OS kill/電源断、正式署名・配布権利、選手事実の正式確定は引継ぎ事項。ローカル移行は開始していない。カバレッジ参考目標や完全SBOMの追求を追加実施していない。

## モデル

実行環境からメインモデルと推論強度を確認できなかったため、GPT-6 Luna/軽の使用を断定しない。サブエージェントなし。

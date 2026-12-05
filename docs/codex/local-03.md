# Local 03 — Windows SQLiteテスト保守・Android SDK受入・最終ローカルビルド

2026-12-05
開始: codex-work/local-02 / e7e101ce9fa9910f30b9dc23df3cb94317287a76
Cloud製品基準: codex-work/batch-20 / 4086ad91ff2d02b17c60303ada746d1eefc635ca
作業・保存: codex-work/local-03
main基準: ef71554180084bbbecc5575c14581e7a434b8f1c
選手候補（読取専用）: player-data-review/2026-12-02 / 55949e0b6ac47d35fecfc2286908eed0f1d4d57c

## 0. 目的・権限・進め方
Local02のbyte整合性対策、専用.NET環境、両v2 validator/Python/analyzer/NuGet検証をChatGPTが承認。Windows C# suiteの4失敗とAndroid SDK license/package不足が残る。今回、SQLiteテストの原因調査、必要な限定テスト修正、全suite、Android専用環境の不足解消、clean Debug/Release、APKの検証、受入準備を1回の指示でまとめて実施する。途中で独立して進められる作業を停止しない。ライセンス待ちでも先にテスト保守・検証を完了させる。既存製品/データに影響しない独立作業は都度の承認を求めず進める。原因が製品側に及ぶ場合は証拠・最小修正案を報告し、製品変更の承認は別途必要。
原則GPT-6 Luna、推論強度「低」（Low/軽）。明示指定なしに変更しない。Superpowersを実使用し、using-superpowers、systematic-debugging、receiving-code-review、writing-plans、test-driven-development、executing-plans、requesting-code-review、verification-before-completionを必要に応じ適用。独立レビューは今回のテスト差分と環境/成果物安全性に限定。実際のモデル/skill/独立レビュー可否を記録。利用不能の場合は明記し可能な安全な検証を継続。無用な全面監査・全性能測定・coverage追求を行わない。
参照: docs/phase0/local-02.md、local-02-acceptance.md、player-data-byte-handling-windows.md、local-01-acceptance.md、batch-20.md、coverage-batch-20.md、apk-artifact-license-batch-20.md、local-codex-handover.md、global.json、tools/cloud/README.md。開始時にAGENTS.md（存在する場合）、ユーザー指示、status/branch/HEAD/remotes、未追跡/未commit差分、workflowを確認。隔離worktreeから開始。既存作業の破棄・reset --hard・git clean・強制checkout/force pushは禁止。指示書branch参照専用。
本指示で許可されるrepo変更は、Windows失敗の原因が確定した場合のテスト用fixture/cleanup（原則tests/OneRugbyNavi2.Core.Tests/ScheduleCacheStoreTests.csと必要最小限のテスト補助のみ）、新規検証資料・必要な環境手順の追記。製品C#/XAML/設定/SDK指定/依存/選手データ/manifest/NOTICEのblob変更は禁止。.gitattributesの既存限定対策維持。テストの期待値・検証項目を弱めない。必要な製品修正は提案・報告にとどめる。端末install/データ操作、main統合、配布は別承認。

## 1. 環境保全（最優先、すべてのdotnet起動前）
Local02で.NET CLI first-runがCurrentUser\MyにHTTPS開発証明書を2件生成したと表示し、2件を削除した。1件は作業前のsnapshot不在により既存証明書でなかったことを証明できない。既存環境を確実に元に戻したとは判断しない。再発防止としてMicrosoft公式 https://learn.microsoft.com/ja-jp/dotnet/core/tools/dotnet-environment-variables と https://learn.microsoft.com/ja-jp/aspnet/core/security/enforcing-ssl を参照。
専用toolchainを起動するすべての親/子processで、最初のdotnet --version等より前に DOTNET_GENERATE_ASPNET_CERTIFICATE=false を設定し、継承を確認する。永続環境変数を変更しない。必要ならDOTNET_CLI_HOME等を専用rootに固定。DOTNET_NOLOGOのみで証明書生成防止としない。既存証明書storeは変更しない。必要範囲のread-only fingerprint/件数等の比較を作業開始前・終了時に行い、秘密鍵や証明書本体を取得/保存しない。証明書の追加生成・trust・削除・clean・推測での復元は禁止。特に dotnet dev-certs https --clean、--trust、Remove-Item Cert: 等は実行しない。予期しないstore変更があれば記録し、勝手に削除・修復せず、その操作は停止して報告。ASP.NET開発証明書とAndroid APKのdebug署名鍵は別物。Android buildの検証用debug署名は既存のdebug鍵を無断置換せず、必要な場合のみ専用検証rootで既存手順に適合する隔離debug鍵を利用する。正式署名鍵の探索・利用・生成/共有は禁止。
既存.NET8/9、IDE、JDK、Android SDK、system/user PATH、registry、証明書を無断更新しない。Local02の専用配置 %LOCALAPPDATA%/OneRugbyNavi2/tooling/dotnet11、dotnet-home、nuget-packages、android-sdk、既存Microsoft JDK17.0.16.8を再利用。既存packageを繰り返しダウンロード/再導入しない。空き容量、実効SDK/workload/JDKのpath/versionを確認。専用process環境だけを変更する。

## 2. Windows SQLiteテスト4失敗の調査・限定修正（SDK licenseと独立に先行）
対象 tests/OneRugbyNavi2.Core.Tests/ScheduleCacheStoreTests.cs 内 LeagueOneDatabaseConcurrencyTests（L188以降）。
- Invalid_replacement_seed_preserves_user_data_and_allows_safe_retry（L213〜251）
- Invalid_first_seed_is_not_installed_as_the_database（L255〜274）
- Invalid_backup_is_not_restored_when_database_file_is_missing（L311〜333）
- Newer_seed_replacements_keep_distinct_valid_backups（L477〜544）
Local02では全464件中460成功/4失敗/skip0。class単独15件でも4件失敗。全てfinally内Directory.Delete(root, recursive:true)でleagueone.dbのWindows sharing violation。Cloud Linux 464成功。ChatGPTの静的確認: LeagueOneDatabase.cs L216 CreateConnection()は Data Source={DatabasePath} のdefault pooling、GetSummaryAsync等はawait using。テストのverify/currentReader/pooledReaderもdefault poolingを使う。上記4件のfinallyには対象poolのClearPoolがない。一方、ReadAndValidateDatabaseVersionやprobe helperはPooling=False。Microsoft公式 https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/connection-strings および ClearPool API (https://learn.microsoft.com/en-us/dotnet/api/microsoft.data.sqlite.sqliteconnection.clearpool) ではdisposeでpoolに戻りnative handleが保持され得ることを確認。これは根拠のある原因仮説であり実機Android製品のleakと断定しない。
A. RED: Windows同じ固定SDKで4件（必要なら15件のclass）を再現し、TRX/stack/例外/HResultと実際の失敗位置を記録。finally例外が先行assert/例外を隠していないか確認。reader/command/transaction/connectionのDisposeAsyncが削除前に完了することを実コードで照合。外部process/並列テスト等の原因も必要に応じ確認。隔離fixtureで既存のpooling=true→dispose→削除と、対象pool解放後の削除の差を検証。実ユーザーDBや他processのhandleを操作しない。OS/ウイルス対策の停止、強制process killは不要。
B. GREEN: 原因がpool保持なら、所有する一時rootのDBに対し、全reader/command/transaction/connection終了後、同じ実効接続文字列を用いたSqliteConnection.ClearPoolを呼び、対象poolを解放してからDirectory.Deleteする最小の共通テストhelper等を追加。rootはテスト自身が生成したGUID付き一時rootのみ、外部pathや既存fixture seed/実データは削除しない。ClearPool用connectionは開かず適切にdispose。poolキーの実効接続文字列を確認し、関連poolが複数あれば所有するものだけを処理。ClearAllPoolsを並列テストの汎用cleanupに増やさない。全製品でPooling=Falseにする変更は禁止。特にNewer_seed_replacements...のpooledReaderは製品のpool clear/DB置換を検証する目的があるため、置換前の意図したpool状態を保持し、テスト終了時にのみ対象poolを解放。既存の意味あるassert、旧DB/backup/marker/probe保全、WAL/SHMの確認を削除しない。例外の握り潰し、skip、無条件retry/sleep、cleanup failureの成功扱い禁止。cleanupで別の本来の失敗を隠さない設計を確認。ほかに同じ所有fixture cleanup漏れが明白に成立する場合のみ最小範囲で修正。SharedAppDataCleanupFixture（L25〜44）はschedule-user-v1.dbだけのpool解放とIOException/UnauthorizedAccessExceptionの握り潰しがあるため、共有root内leagueone.dbのpool残留が実証できる場合は、全利用者終了後の対象pool解放・安全なcleanupを限定的に改善。共有rootを利用中に削除しない。既存のClearAllPools（L459、mtime復元試験）は試験意図と影響を確認し、無関係な変更はしない。
C. 検証: 4件のbefore/after、15件class全件、繰返し（少なくとも3回の対象classまたは同等の決定的な確認）でfixture残留/不安定性がないこと。全suiteの通常並列設定でも成功。既存pooledReaderを使った製品DB置換・保全試験が弱体化していないこと。テスト追加/変更は根拠を記録。必要ならWindowsのfile lock/access denied/R04途中cancelを隔離fixtureで確認（本件に関係する範囲のみ）。製品のactive-reader/実端末WAL等は別途。製品コードの変更が必要と判明したら原因・再現・最小案を記録し保留、可能な残作業は進める。
D. 独立レビューを今回のテスト差分・所有範囲・並列性・assert維持に絞り、成立指摘を同Batch内で修正・回帰確認。テストの失敗を隠す対策でないことを証明。

## 3. Android SDKのユーザー本人による受諾と専用package導入
Local02でSDK 11.0.100 / workload set11.0.100.1 / maui-android11.0.0 / Android workload pack37.2.31 / JDK17.0.16.8の導入済みを確認。Android SDK package platforms;android-37.0 / build-tools;37.0.0の存在確認済みだがGoogle license 8件未受諾で導入していない。Debug buildはXA5207。現状の環境は再確認するが、不要なSDK再導入・全体updateを行わない。
ユーザー本人が内容を読んで対話受諾する。既に専用SDK rootで受諾済みなら、その状態と必要packageの実在を確認して進める。ユーザーが本指示を渡した場合、受諾済み必要packageの専用rootへの追加導入を許可する。受諾そのものは代行しない。未受諾なら対話実行可能なterminal/ユーザーによる実行用コマンドを一括提示し、本人の入力に委ねる。非対話環境からyes入力、license fileの捏造/コピーによる回避、AcceptAndroidSDKLicenses=true、TLS/署名無効化は禁止。
公式 https://developer.android.com/tools/sdkmanager とLocal02の実在pathを参照。ユーザーがPowerShellで実行する例（既存SDK Managerを利用し、専用SDK rootを指定。JDK pathはLocal02実績値を確認）:
```powershell
$env:JAVA_HOME = "C:\Program Files\Microsoft\jdk-17.0.16.8-hotspot"
$env:PATH = "$env:JAVA_HOME\bin;$env:PATH"
$sdk = "$env:LOCALAPPDATA\OneRugbyNavi2\tooling\android-sdk"
$manager = "$env:LOCALAPPDATA\Android\Sdk\cmdline-tools\latest\bin\sdkmanager.bat"
& $manager "--sdk_root=$sdk" --licenses
# 本人が必要なライセンスを確認・受諾した後のみ
& $manager "--sdk_root=$sdk" --install "platforms;android-37.0" "build-tools;37.0.0"
```
SDK Managerの実際のpackage ID、license、公式package取得元を確認。必要に応じ既存platform-tools/SDK cmdline toolsは読取利用、追加が必要なplatform-toolsは受諾済みライセンスと専用rootの範囲に限定。既存Android SDK/IDE更新やemulator/Hyper-V/USB設定変更は禁止。必要package未導入/未受諾ならbuildは保留し、テストと可能な検証を完了。現実のblocked項目と次のユーザー操作を記録。SDK/TFMの変更による回避禁止。

## 4. 最終ローカル統合検証・APK
前回実績を重複実行しすぎない。変更したtest suite全件を最終ソースで実行（基準464件、追加があれば増分、失敗0/skip0、revision11 candidate integration test必須）。Python29件、両v2 validator（product revision1 1446人/27shards、candidate revision11 1451人/27shards）、C# candidate validation、analyzer、NuGet4project direct/transitive脆弱性確認は最終tree・環境で必要な範囲を実行。前回とblob/環境不変で再実行しない項目は既往証拠として明示。v1 validator既知代表歴source attribution2件は無断修正せず、追加エラー有無を区別。候補はraw blobまたはbinary-safe取得、git -c core.autocrlf=false archive --output=...等で展開後に全hash照合。既存 .gitattributes の /player-data/**/*.json -text と /LICENSES.txt -text を維持、manifest/データ/NOTICE blob不変。製品ソースblobはBatch20から不変、10ファイル集約値はtest変更前のCloud基準であり、今回test変更後の集約値と混同しない。検証対象最終commit/treeのSHA・変更test path/hash・実行記録を残す。
環境が揃えば新規隔離worktreeからrestore、clean Debug、single-node Release publish（-m:1 -nodeReuse:false -p:UseSharedCompilation=false と明示的AndroidSdkDirectory/JavaSdkDirectory）。既存bin/obj/publish/APKを成功成果として流用しない。最終製品コード・設定はBatch20と同じ。出力の実在path、size、hash、versioned copy、app/Core/Infrastructure Release/afterlink DLL→assembly-store→APK両ABI収録経路を確認。com.tksapec.onerugbynavi2、version1.0.0/10000、minAPI24、target/compile API37、arm64-v8a/x86_64、permission/backup除外、Debug署名fingerprint、LICENSES.txt 26425 bytes/SHA-256 146eda24abf115f7839547c6f23737cb8e4e5421c2593e42bd713ee29bf8467cを確認。Cloud比較値32600490 bytes/SHA-256 22f75551903355101a3ce48dc8e8798d616f86ba50bb0f5887e0f55a8c67ee0d。ローカル署名/ツール差によるhash相違はあり得る。Cloud APKと一致を必須にしない。新APK未生成なら未完了とする。ビルドに失敗した場合はexit/log/原因/再試行条件を記録。製品・依存・TFM・version変更禁止。証明書副作用の最終read-only確認。正式署名/配布/権利は別工程。

## 5. 実機受入準備
Local01 A01〜A15及びLocal02受入表を引き継ぎ、新APKの実在path/hash/署名と端末候補の非侵襲的な確認、旧APKとの互換、合成データによる試験計画を更新。端末が未接続なら未実施。ユーザーにUSB接続または隔離Emulatorを準備する条件を提示する。実機/Emulatorへのinstall/overwrite/uninstall/pm clear/端末設定変更/データ抽出/障害注入/正式配布は別の明示承認まで行わない。署名不一致の回避として既存アプリを削除しない。実データを使わない。TalkBack、画面、offline、旧版migration/WAL/backup/restore等は未確認のまま区分する。

## 6. 成果物・Git・終了
docs/phase0/local-03.mdにWindows4失敗の原因/RED/GREEN、対象poolとcleanupの安全性、テスト再実行/独立レビュー、証明書事前/事後状況（既往1件の不確実性を保持）、専用SDK/ライセンス、build/APK/残件をまとめる。必要に応じ local-03-acceptance.md、Windows手順資料を追加。過去の記録は履歴として残す。秘密鍵・証明書本体・個人情報・端末ID・実データ・APK・SDK・候補データ・巨大ログをcommitしない。固定開始SHAを祖先とするcodex-work/local-03への通常commit/pushのみ許可。同名branchがあれば履歴保護。main/Cloud/Local01/02/codex-instructions/候補branchを変更しない。force push、merge、PR、release、GitHub Actions起動、外部送信禁止。workflowがpushで起動するなら保留。git diff --check、staged check、製品/選手data blob不変、remote SHA一致、保護branch不変、cleanを確認。
日本語で結果、テスト件数・4件の原因と改善、証明書変更有無、Android導入状況、APK情報、残件、Superpowers/モデル確認可否、commit/remote SHAを報告して停止。ライセンス承諾・端末作業が未完了の場合は部分完了とし、必要なユーザー操作を1回分に整理する。実機・製品修正・main統合・正式配布を独断で開始しない。

# Local 03 — Windows SQLite test cleanup・Android SDK・ローカルAPK

実施日: 2026-12-05 (JST)

- 指示書: `docs/codex/local-03.md` @ `b9e62b4446d6f4028de9bad19afa5c03cac79808`
- 開始: `codex-work/local-02` @ `e7e101ce9fa9910f30b9dc23df3cb94317287a76`
- 検証基準: `codex-work/batch-20` @ `4086ad91ff2d02b17c60303ada746d1eefc635ca`
- 選手候補 (読取専用): `player-data-review/2026-12-02` @ `55949e0b6ac47d35fecfc2286908eed0f1d4d57c`
- 作業・保存branch: `codex-work/local-03`
- テスト修正commit (APK/test対象source): `20af529656d14940bc1077a9dafaf62d5848c032`
- test source `tests/OneRugbyNavi2.Core.Tests/ScheduleCacheStoreTests.cs`: Git blob `b25d0382857275edf92e3839dabcbf307639a69e`, SHA-256 `259F78553E169EB27BB2240AC06454640449EE78905CE77D39DD8F42B5B75B23`

## 判定

Windowsで再現していた4件のtest cleanup失敗を、所有する一時SQLite DBのpool解放とtest-only接続設定で修正した。Concurrency class 15件を3回連続で実行し、全suiteはcandidate integrationを含む464/464 pass・skip 0。Python 29件、product/candidate v2 validator、analyzer、4 projectのNuGet脆弱性scanも確認した。専用Android SDKにAPI37、Build Tools 37.0.0、Platform Toolsを追加し、clean Debug buildとRelease publishが成功。Release APKの構成、debug署名、notice bytes、両ABI assembly-store経路を検証した。

実機/Emulatorは未接続のため受入操作は未実施。端末へのinstall、既存appの上書き、uninstall、データ操作、配布、正式署名、main統合は行っていない。

## 証明書store保護

最初の.NET CLI起動より前に公式手順に従い`DOTNET_GENERATE_ASPNET_CERTIFICATE=false`を設定した。各`dotnet`/MSBuild親processで設定を確認し、子processへ継承させた。`DOTNET_ROOT`、`DOTNET_CLI_HOME`、`NUGET_PACKAGES`、`JAVA_HOME`、`ANDROID_HOME`、`ANDROID_SDK_ROOT`、`PATH`は必要な各processにだけ設定し、永続環境変数・registry・global PATHは変更していない。

作業開始前後で`Cert:\CurrentUser\My`は2件のまま、fingerprintは以下の2件で完全一致。証明書の追加、trust、削除、秘密鍵・証明書本体の取得は行っていない。既存Debug keystoreは作業前から存在し、サイズ2,618 bytes、最終WriteTime 2026-05-01 13:27:33のままで、生成・置換していない。

- `799D9CBD90A1B0333619B9140D83E5FAB6911008`
- `9C93C36227F30A67ECE4DC7C404542A4DB0B3AFB`

Microsoft公式 [.NET環境変数](https://learn.microsoft.com/ja-jp/dotnet/core/tools/dotnet-environment-variables) と [ASP.NET Core HTTPS開発証明書](https://learn.microsoft.com/ja-jp/aspnet/core/security/enforcing-ssl) を参照。Local 02の誤生成2件は削除済みだが、1件は作業前snapshotがなく当時の存在有無が不確実だった。今回の作業ではstore fingerprintが不変であることを確認した。

## Windows SQLite testの原因と修正

### RED・原因確認

修正前に`LeagueOneDatabaseConcurrencyTests`をWindows/固定.NET 11.0.100で実行。15件中11 pass・4 fail。対象4件は最初にdirectory cleanupの`IOException`を再現した。例外は一時root中の`leagueone.db`をWindowsが使用中と報告し、stackはtest `finally`の`Directory.Delete`を指した。

ソース上、`LeagueOneDatabase.CreateConnection()`と`GetSummaryAsync()`は`Data Source={DatabasePath}`の既定poolingを使う。`await using`でconnectionを閉じても、SQLiteはconnectionをpoolへ返してnative handleを保持し得る。失敗testは自ら生成したGUID付きrootをすぐ削除していた。`Invalid_replacement_seed...`では、この問題に加えてtest自身のprobe書込/verify connectionが既定poolingのまま残り、cleanup前の`File.ReadAllBytes`を妨げることもRED後に確認した。

### GREEN・安全範囲

対象ファイルは`tests/OneRugbyNavi2.Core.Tests/ScheduleCacheStoreTests.cs`のみ。

- 所有する一時root用`DeleteOwnedDatabaseRoot` helperを追加。rootの`leagueone.db`と完全に同じ`Data Source`文字列の未open `SqliteConnection`で、そのpoolだけ`SqliteConnection.ClearPool`し、connection dispose後にrecursive deleteする。対象rootは各testが生成する一意なtemp directoryに限る。cleanup例外を握り潰さない。
- `Invalid_replacement_seed...`のtest専用probe書込/verify接続だけ`Pooling=False`にした。製品connection設定は変更していない。これらは手動DB hash/read assertionのためのtest接続であり、pooling動作の検査ではない。
- 指定4 testの終端cleanupにhelperを使用。特に`Newer_seed_replacements...`の既定pooling `pooledReader`は意図どおり置換前に存在し、製品のpool clear/DB置換動作を検証した後、test終端にだけcleanup helperがpoolを解放する。
- 意味あるassert、probe/旧DB/backup/marker/hash保全、WAL/SHM assertを維持。`ClearAllPools`、retry/sleep、skip、製品コード変更、shared fixture変更は行っていない。共有root上のpool漏れは今回の4失敗では再現せず、SharedAppData fixtureは変更なし。

独立レビューは指摘なし。確認範囲は指定diff、temp root所有性、pool key/終了順、既存assertとpooledReader、並列安全性、shared fixture。レビュー担当はレビュー範囲に従いtestを再実行していない。

## Android SDK専用環境

SDK/workload/JDKはLocal 02の専用.NET配置を再利用。初回のAndroid SDK install時、SDK Managerは専用root用にGoogle licenseを受諾していないと表示し、packageをskipした。ユーザーが専用rootに対する`--licenses`を対話実行して内容を確認・受諾した旨を返信した後、下記packageだけ専用rootへ追加した。自動入力・license fileの捏造/コピーはない。

- root: `%LOCALAPPDATA%\OneRugbyNavi2\tooling\android-sdk`
- `platforms;android-37.0` (Platform API 37.0, extension level 22)
- `build-tools;37.0.0`
- `platform-tools` (この専用rootで.NET Android SDK resolverがSDKを認識するのに必要。`platform-tools\adb.exe`を確認)
- SDK Managerは既存 `%LOCALAPPDATA%\Android\Sdk\cmdline-tools\latest` を読み取り利用。既存Android SDK/IDEや.NET8/9、JDK、system/user PATHは置換・更新していない。

初回buildが既定`%LOCALAPPDATA%\Android\Sdk`へfallbackした原因は、専用SDK rootに`platform-tools\adb.exe`がなくSDK resolverのpath validationが失敗していたこと。使用中のroot/packageをdiag logで確認後、`platform-tools`のみ追加すると専用rootが解決された。TFM/APIは変えていない。

## Test・validator・build結果

| 検査 | 結果 |
|---|---|
| RED: 変更前 concurrency class | 15件中11 pass / 4 fail。Windows一時DB handle保留を再現。 |
| GREEN: 対象4件 | 4/4 pass、skip 0。 |
| concurrency classの再発確認 | 15/15 pass、skip 0を3回連続。 |
| C#全suite (candidate manifest指定) | **464/464 pass、fail 0、skip 0**。candidate production distribution validator testはTRX上でPassed。 |
| Python unittest | 29 pass。 |
| product v2 validator | revision 1、1,446 players / 27 teams / 27 shards、valid。 |
| candidate v2 validator | revision 11、1,451 players / 27 teams / 27 shards、valid。candidateはremote Git blobから`core.autocrlf=false`のbinary-safe archiveで展開し検証。 |
| v1 player catalog validator | 既知のrepresentative-history source不足2件 (ハンター・パイサミ、グラント・ウィリアムズ) のみ、追加errorsなし。 |
| .NET solution restore | 3 projects成功。 |
| `dotnet format analyzers ... --verify-no-changes --no-restore` | exit 0。 |
| NuGet direct/transitive vulnerability scan | app/Core/Infrastructure/Core.Testsの4 project全て、vulnerable packageなし。 |
| clean Debug Android build | exit 0、warning 0 / error 0。 |
| Release publish | exit 0。 |

作業中、初回の「全464件」試験前に4件だけ修正後確認し、その後に同じ修正済みtreeで全suiteを通常並列設定で実行した。Python/test data/production sourceはLocal 02以降変更なし。製品・manifest・選手データ・LICENSES blobは変更していない。`/player-data/**/*.json -text`、`/LICENSES.txt -text`の`.gitattributes`対策を維持。

## APK静的検証

Release APKは新しいLocal 03 worktreeのclean source buildで生成した。検証artifactはdebug署名であり、正式配布用ではない。

- APK: `bin/Release/net11.0-android/publish/com.tksapec.onerugbynavi2-Signed.apk`
- size: 31,920,420 bytes
- SHA-256: `E7169FBB516FB9FDBEA14EE1F4CB8E50F0CB5E285D6377E77539A786D0B4018D`
- versioned copy `bin/Release/net11.0-android/OneRugbyNavi2-v1.0.0.apk` はpublish APKと全bytes一致。
- `aapt dump badging`: package `com.tksapec.onerugbynavi2`, version `1.0.0` / code `10000`, min API 24, target/compile API 37, `arm64-v8a` + `x86_64`。
- Permissions: `INTERNET`, `ACCESS_NETWORK_STATE`とMAUI dynamic receiver用permission。余分な位置情報等のpermissionなし。
- Manifest: `allowBackup=true`。backup rulesとAndroid 12+ data extraction rulesの両方にdatabase全体と`schedule-user-v1.db` / WAL / SHM / journal exclusionがcompile後APK内にあることを確認。
- APK `assets/LICENSES.txt`: 26,425 bytes / SHA-256 `146eda24abf115f7839547c6f23737cb8e4e5421c2593e42bd713ee29bf8467c`、repo sourceと全bytes一致。
- `apksigner verify`: v2/v3 successful、signerはAndroid Debug、certificate SHA-256 `9a1d8803e3cbb684d32692f2a246a9f8d63f17350855c405e63f56c736bfe8bc`。Cloud検証APKのdebug certificateとは異なるため、既存appの更新に使えるとは扱わない。
- Release afterlinkの`OneRugbyNavi2.dll`, `OneRugbyNavi2.Core.dll`, `OneRugbyNavi2.Infrastructure.dll`は両ABI分を生成。各ABIの`assembly-store.so.manifest`に3 assemblyが存在し、APK内`lib/<abi>/libassembly-store.so`中に生成`assembly-store.so` bytesがoffset 16,384で一致することを確認。
- Cloud比較APK: 32,600,490 bytes / SHA-256 `22f75551903355101a3ce48dc8e8798d616f86ba50bb0f5887e0f55a8c67ee0d`。Windows SDK/native packaging/debug signer差によりhash/sizeは異なる。

## 実機受入と残件

- ADB `devices -l`は空。実機/Emulatorなし。install、上書き、uninstall、端末設定・データ操作は行っていない。
- APKと既存端末appの署名fingerprintが異なる場合は停止し、uninstallで回避しない。Local 03 APKはrelease/debug署名確認用artifactであり、配布/正式署名・更新用ではない。
- [`local-03-acceptance.md`](local-03-acceptance.md)を作成し、Local01 A01〜A15を引き継ぐ端末条件、合成データ計画、install前の安全確認を整理。
- Android APKは静的検査まで。UI、TalkBack、offline/通信復帰、実端末migration/WAL/backup/restoreは未確認。

## Git・レビュー・Superpowers

- 許可scopeの変更: test file 1点と本記録、受入準備記録。product C#/XAML、project/SDK specification、manifest、選手データ、NOTICE/`LICENSES.txt` blobは不変。
- Commit `20af529656d14940bc1077a9dafaf62d5848c032`にはtest sourceのみを含む。docs commit/push SHAは履歴により追記確認。
- Independent review: 実施、指摘なし。自己レビューと区別。
- Superpowers実使用: `using-superpowers`, `using-git-worktrees`, `systematic-debugging`, `writing-plans`, `test-driven-development`, `receiving-code-review`, `requesting-code-review`, `verification-before-completion`。既存4 failing testsでREDを観測し、最小fixture修正後にGREEN/full suiteを確認。
- Main runtimeのmodel/reasoning metadataを取得できず、ユーザー指定GPT-6 Luna / Lowの実効設定は独立確認できない。Independent reviewerはGPT-6 Luna / lowを明示指定。
- 開始SHAにGitHub Actions workflowはなく、Local03 remote branchもpush前は存在しないことを確認。push後のremote SHAを報告。

# Local 02 — Windows byte整合性対策・環境整備・統合検証

実施日: 2026-12-05 (JST)

- 指示書: `docs/codex/local-02.md` @ `79453ae7b54f2e461fffae63f286160e7c67f336`
- 開始: `codex-work/local-01` @ `6e68afe74d5f186fa5b08d54a33f934711872aa3`
- 検証対象: `codex-work/batch-20` @ `4086ad91ff2d02b17c60303ada746d1eefc635ca`
- 候補: `player-data-review/2026-12-02` @ `55949e0b6ac47d35fecfc2286908eed0f1d4d57c`
- main基準: `ef71554180084bbbecc5575c14581e7a434b8f1c`

## 判定

Windows改行変換の再現と、byte-sensitive対象を限定した`.gitattributes`対策、raw blobに基づく両v2 dataset検証、Python testsは完了。固定.NET SDK/workloadとsolution restore/analyzer/NuGet検査を実施した。C#全464件は460 passed / 4 failed / 0 skipped。4件はWindowsで一時SQLite DB directoryを削除するfinally内のsharing violation。API37のAndroid SDK packageはGoogle license未受諾のため導入せず、Debug buildとAPK生成・検証、実機受入は未完了。

製品C#/XAML、test source、project/SDK指定、manifest/shard Git blob、選手データは変更していない。repo差分は`.gitattributes`と本資料3点のみ。環境packageは専用ユーザーrootへ追加した。global PATH, DOTNET_ROOT, JAVA_HOME, Android SDK, registry, global Git settingsは変更していない。`dotnet` first-runがCurrentUser\MyへHTTPS dev certificateをinstallしたと2回表示した。最初に確認できたfingerprint `7573D8C4E81E24823ACC935121A57E5E3CC2BA3C`は削除したが、初回前のstore snapshotがなく、これが事前に存在しなかったことを独立確認できない。2回目の`2724569C48A277205D0F51205950160F722D6E41`は実施日当日開始の新規certificateであり、削除した。既存の期限切れcertificateは残した。`--trust`は実行していないため、certificate trust storeは変更していない。SDK導入・確認でCurrentUser\Myに対する副作用が発生した点と1件の事前状態不確実性を報告する。今後このSDKでdotnet CLIを起動するとfirst-run certificateが再作成される可能性がある。

## 原因調査・再発防止

global Git config `core.autocrlf=true`、対象pathに属性なし。属性なしworktreeではindexがLF、worktreeがCRLF。Local01のcandidate JSON実測値はLF Git blobからCRLFに変換した値と一致した。さらに固定candidateから`git archive`を実行し、archive内tar member自体が150,083 bytes / SHA `e07c…9167`になることを再現した。`git -c core.autocrlf=false archive`のmemberはGit blob 150,082 bytes / SHA `da70…a6f5`と一致したため、今回の再現経路の変換箇所はtar展開ではなくarchive生成時と確定。

限定属性を追加: `/player-data/**/*.json -text` と `/LICENSES.txt -text`。後者は既存APK記録の原本byte一致契約に基づく。新規worktreeの`core.autocrlf=true` / `false`両方で、対象JSONとLICENSESのindex/worktree bytesを照合し一致を確認。属性適用後のproduct archive memberもraw blobと一致。既存blobのSHAは不変。最初のLocal02 worktreeは属性追加前にcheckoutしたため、31個の対象worktree filesがglobal設定によるCRLF bytesのまま残っていた。開始時clean状態の対象だけを列挙し、各作業ファイルがCRLF変換のみであることを確認後、HEAD raw blobsの同一bytesへ復元した。index更新後もstaged data diffは0 files/0 hunks。1 byteをLF→CRLFにした一時fixtureはv2 validatorが`shard size mismatch`で拒否し、検証緩和がないことを確認。

GitHub公式[gitattributes](https://git-scm.com/docs/gitattributes.html)の`text`属性のcheckout変換仕様に沿う限定対策。byte取得手順は[`player-data-byte-handling-windows.md`](player-data-byte-handling-windows.md)に記録。

### 固定blob・集約値

- Batch20 product team123: blob `3092644fdac8bbf4ea438a0174e9a2a901321826`, 123,070 bytes, SHA-256 `c9c50f043209ed4c0db9f2de4b2199fa5545650819f2f5b5de1b52777611d581`。manifest一致。
- Revision11 candidate team123: blob `afe6fd84318271f69d67a4367329223b9022c1d9`, 150,082 bytes, SHA-256 `da70dc9f5a70b3a7cb8cc832f106382eda7f44d74ffc8b73b2dadfaae444a6f5`。manifest一致。
- Product revision1 27 shardとrevision11 candidate 27 shardをraw `git cat-file blob` bytesで一時rootへ書き出し、全shard byteLength/SHA照合後にvalidator実行。両方とも成功。Product: season 2026-27, 1,446 players, 27 teams, 27 shards。Candidate: revision11, 1,451 players, 27 teams, 27 shards。
- Batch19→20の指定10 C# raw Git blobsをpath/NUL/blob/NULの順で再計算: `0f84fff2986ea37c49d426cdd5412172a063e70932e13aecd7674785e5376f09`。Cloud記録と一致。
- `LICENSES.txt`: 26,425 bytes, SHA-256 `146eda24abf115f7839547c6f23737cb8e4e5421c2593e42bd713ee29bf8467c`。元Git blob/Cloud記録と一致。

## 専用Windows開発環境

既存環境を置換せず、以下のユーザー専用pathに配置した。

- .NET SDK: `C:\Users\e1399\AppData\Local\OneRugbyNavi2\tooling\dotnet11`。公式.NET 11.0 release metadata記載のWindows x64 ZIP SHA-512 `5cdd9122c84873f090038548ebe8a4786e5c50a6b1b9792ca2c6dab82fd74a0d7f1d6cdf59e7dcd25e4903dd44f37af5d7ed73ecd3bca4d0cce948b5572452c3`とダウンロード物を照合、一致後展開。`dotnet --version` = 11.0.100。
- workload set 11.0.100.1、`maui-android` workload 11.0.0を上記SDKへ追加。Android workload pack 37.2.31。
- 検証process限定の`DOTNET_ROOT`, `DOTNET_CLI_HOME`, `NUGET_PACKAGES`, `JAVA_HOME`, `ANDROID_HOME`, `ANDROID_SDK_ROOT`, `PATH`を使用。既存Microsoft JDK 17.0.16.8を再利用。build時に`JavaSdkDirectory`を明示し、PATH上のOracle JRE 8誤検出を解消。
- 専用Android SDK root: `C:\Users\e1399\AppData\Local\OneRugbyNavi2\tooling\android-sdk`。SDK Managerで公式package ID `platforms;android-37.0` / `build-tools;37.0.0` の存在を確認。license 8件が未受諾で、license本文と対話promptを表示するところまで確認した。自動入力なしで両packageをskipし、導入していない。Android SDKのplatform-tools/emulatorも導入していない。
- 実機/ADB: `adb devices -l`は空。Emulatorなし。
- 環境構築時のSDK/CLI挙動・受諾後の再開手順は以下。Android licenseはユーザー本人による確認・対話受諾が必要。

```powershell
$tool = "$env:LOCALAPPDATA\OneRugbyNavi2\tooling"
$env:DOTNET_ROOT = "$tool\dotnet11"
$env:DOTNET_CLI_HOME = "$env:LOCALAPPDATA\OneRugbyNavi2\dotnet-home"
$env:NUGET_PACKAGES = "$env:LOCALAPPDATA\OneRugbyNavi2\nuget-packages"
$env:JAVA_HOME = "C:\Program Files\Microsoft\jdk-17.0.16.8-hotspot"
$env:ANDROID_HOME = "$tool\android-sdk"
$env:ANDROID_SDK_ROOT = $env:ANDROID_HOME
$env:PATH = "$env:DOTNET_ROOT;$env:JAVA_HOME\bin;$env:PATH"
& "$env:JAVA_HOME\bin\java.exe" -version
& "$env:DOTNET_ROOT\dotnet.exe" workload list
```

Google licenseを本人が読んで受諾する場合は、既存SDK managerを使い専用rootへ次を実行後、packageをinstallする。`yes` pipeや`--licenses`自動承諾をしない。

```powershell
$sdkmanager = "$env:LOCALAPPDATA\Android\Sdk\cmdline-tools\latest\bin\sdkmanager.bat"
& $sdkmanager --sdk_root=$env:ANDROID_HOME --licenses
& $sdkmanager --sdk_root=$env:ANDROID_HOME --install "platforms;android-37.0" "build-tools;37.0.0"
```

Microsoft公式[.NET install script](https://learn.microsoft.com/dotnet/core/tools/dotnet-install-script)、[workload install](https://learn.microsoft.com/dotnet/core/tools/dotnet-workload-install)、[release metadata](https://builds.dotnet.microsoft.com/dotnet/release-metadata/11.0/releases.json)、Google公式[SDK Manager](https://developer.android.com/tools/sdkmanager)を参照した。

## テスト・build・検査

対象HEADはBatch20 SHAからLocal02の属性commitを追加した状態。NuGet cacheは専用path。

| 項目 | 結果 |
|---|---|
| `dotnet restore tests/OneRugbyNavi2.Core.Tests/OneRugbyNavi2.Core.Tests.csproj` | 成功。 |
| `dotnet restore OneRugbyNavi2.sln` | 成功、3 projects。 |
| C#全suite + revision11 candidate integration test | **464 total / 460 passed / 4 failed / 0 skipped**。candidate manifest環境変数を指定。TRXは一時領域のみ。 |
| C#失敗4件 | `LeagueOneDatabaseConcurrencyTests.Newer_seed_replacements_keep_distinct_valid_backups`, `Invalid_backup_is_not_restored_when_database_file_is_missing`, `Invalid_replacement_seed_preserves_user_data_and_allows_safe_retry`, `Invalid_first_seed_is_not_installed_as_the_database`。全てtest finallyの`Directory.Delete`がSQLite `leagueone.db`使用中にWindows `IOException`。単独class runでも15中4件再現。製品/testは不変。Cloud Linux baseline 464/0/0との環境差。 |
| `dotnet format analyzers ... --verify-no-changes --no-restore` | 成功、exit 0。 |
| app/Core/Infrastructure/Core.Tests NuGet vulnerability scan | 4 projectすべて該当packageなし。 |
| Python `python -m unittest discover -s tests -p 'test_*.py' -v` | 29件成功、0失敗。 |
| product v2 validator | 27 shard成功、1,446 players / 27 teams。 |
| revision11 candidate Python validator | 27 shard成功、1,451 players / 27 teams。 |
| v1 `validate_player_catalog.py` | exit 1、1,446 players / 27 teams / 7,492 sources。既知代表歴source不足2件 (ハンター・パイサミ、グラント・ウィリアムズ)、warning 0。 |
| Debug Android build | exit 1、XA5207: Android SDK Platform API37.0 `android.jar`なし。JDK17を明示後も同じSDK blocker。Target/APIを下げず。 |
| Release publish / APK artifact | 未実施。API37 package未導入のため新APKなし。Cloud基準APK情報をLocal02生成物として扱わない。 |

### APK/署名

ローカルAPK path/hash/署名/assembly lineageは**なし**。検証buildがAndroid API37 package不足で停止したため。Cloud比較基準は32,600,490 bytes / SHA-256 `22f75551903355101a3ce48dc8e8798d616f86ba50bb0f5887e0f55a8c67ee0d`、Cloud Debug certificate SHA-256 `9d840b5d4d2bac5e53a315284aef5200187a46711ff7dcd80f432ffbe0e0cb51`であり、device-install用のローカルartifactではない。

APKを得た後も、package/version/API/ABI/merged permissions、APK `LICENSES.txt`の26,425 bytes/hash、Debug certificate fingerprint、release assemblies/afterlink/assembly-store/両ABI payloadを実ファイルから確認する必要がある。正式署名鍵、配布、端末install/update/uninstall、実データ操作、main統合は別承認。

## 実機受入準備・残件

[`local-01-acceptance.md`](local-01-acceptance.md)のA01〜A15は履歴として維持。今回の実施で実機操作なし、受入完了なし。次に必要な操作は次のとおり。

1. ユーザーがAndroid SDK license 8件の内容を確認し、専用rootの` sdkmanager --licenses`を対話実行して受諾。その後Platform37.0とBuild-tools37.0.0を同じ専用SDKへinstallする。今回は自動承諾していない。
2. .NET SDK 11.0.100/workload 11.0.100.1、JDK17、専用SDK rootを再確認。Debug build、single-node Release publish、APK metadata/signature/assembly lineageを再実施・記録。
3. APK hash/署名と端末OS/API/ABI/既存app署名/version/DB保全を照合。USB端末または別途承認済みの隔離Emulatorを用意し、明示承認を受けるまでinstall/data操作を行わない。
4. Windows fixture test cleanupの4失敗について、test source変更は本工程の許可外。テスト保守工程でpool clearとfixture cleanupをレビュー・修正する案を別途提示する。

## Git・レビュー

- 変更: `.gitattributes`, `docs/phase0/local-02.md`, `docs/phase0/local-02-acceptance.md`, `docs/phase0/player-data-byte-handling-windows.md`。
- Batch20 product/test/data raw blob diffはなし。v2 dataset・LICENSES blobは追加commit前後でSHAが不変。Superpowers手順の独立レビューを別レビュアーへ依頼し、指摘なし。対象: 指示書、4変更ファイル、属性patternと既存blob不変性、検証記録整合。レビュー担当はtest/byte validatorを再実行していない。実機未確認。
- Superpowers: `using-superpowers`, `brainstorming`(指示書が詳細で承認済み作業なので対話gateは適用せず)、`writing-plans`, `using-git-worktrees`, `systematic-debugging`, `verification-before-completion`, `requesting-code-review`を使用。
- 実効モデル名/推論強度の取得機能がなく、GPT-6 Luna / Lowの実使用は環境から独立確認できない。未確認事項として報告する。
- GitHub Actions workflowは開始SHA上で存在しない。branch pushによるActions起動はない。commit/push/remote SHA一致/cleanは完了後に追記する。

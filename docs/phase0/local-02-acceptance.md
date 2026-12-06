# Local 02から実機受入へ移るための前提

詳細な手動caseは[`local-01-acceptance.md`](local-01-acceptance.md)のA01〜A15を引き継ぐ。本書はLocal 02で追加確認した環境条件と、次工程へ移る順序を記録する。実機やEmulatorへのinstall/data操作を承認する資料ではない。

## 現在の状態

| 項目 | 確認結果 | 次の操作 |
|---|---|---|
| .NET | 専用ユーザーrootにSDK 11.0.100、workload set 11.0.100.1、maui-android 11.0.0。solution restore/analyzer/NuGet検査済み。 | 専用`DOTNET_ROOT`/`DOTNET_CLI_HOME`を設定し継続利用。 |
| JDK | Microsoft JDK 17.0.16.8が既存。PATH上のOracle JRE 8誤検出は、build時に`JavaSdkDirectory`明示で解消。 | build子processにだけ`JAVA_HOME`/`JavaSdkDirectory`指定。 |
| Android SDK | Google SDK Managerに`platforms;android-37.0`、`build-tools;37.0.0`あり。専用rootへのinstallはlicense 8件未承諾でskip。 | ユーザー本人がlicenseを読んで対話受諾後、専用rootへpackage install。自動承諾禁止。 |
| APK | Local 02 APKなし。API 37 `android.jar`不足でDebug buildがXA5207。 | license/package install後にDebugとReleaseを生成・静的検証。 |
| 端末 | `adb devices -l`空、Emulatorなし。 | USB端末接続または隔離Emulatorを別途承認の範囲で用意。端末設定や仮想化設定は変更しない。 |
| C# suite | 464件: 460 passed / 4 failed / 0 skipped。4件はWindows `leagueone.db` file handleでfixture cleanup失敗。 | Test保守工程でSQLite poolingとcleanup順序を確認。Local 02ではtest source不変。 |

## 実機作業前のゲート

1. Android license本文を確認し、専用SDK root用SDK Managerで本人が対話受諾する。予定root: `%LOCALAPPDATA%\OneRugbyNavi2\tooling\android-sdk`。SDK Manager: `%LOCALAPPDATA%\Android\Sdk\cmdline-tools\latest\bin\sdkmanager.bat`。
2. Platform 37.0 / Build-tools 37.0.0を専用rootへinstallする。SDK/IDE既存配置を更新・置換しない。
3. 新規clean Debug buildとsingle-node Release publishを実行。APK path、size、SHA-256、package/version/API/ABI/permissions、Debug certificate fingerprint、LICENSES原本byte一致、Release assembly/afterlink/APK両ABI lineageを記録する。
4. 端末接続後に非侵襲的にOS/API/ABI/画面条件を取得する。対象APKと端末上既存appのpackage/version/署名を照合。旧APKとユーザーデータの保全計画を作る。署名不一致をuninstallで回避しない。
5. 明示的な別承認後にのみ、対象を隔離端末と合成データに限定してA01〜A15を実施する。install/update、アプリ削除、pm clear、端末設定変更、実データ抽出、factory reset、障害注入は事前承認なしに行わない。

## 次回の検証build用process設定

```powershell
$tool = "$env:LOCALAPPDATA\OneRugbyNavi2\tooling"
$env:DOTNET_ROOT = "$tool\dotnet11"
$env:DOTNET_CLI_HOME = "$env:LOCALAPPDATA\OneRugbyNavi2\dotnet-home"
$env:NUGET_PACKAGES = "$env:LOCALAPPDATA\OneRugbyNavi2\nuget-packages"
$env:JAVA_HOME = "C:\Program Files\Microsoft\jdk-17.0.16.8-hotspot"
$env:ANDROID_HOME = "$tool\android-sdk"
$env:ANDROID_SDK_ROOT = $env:ANDROID_HOME
$env:PATH = "$env:DOTNET_ROOT;$env:JAVA_HOME\bin;$env:PATH"

dotnet build OneRugbyNavi2.csproj -c Debug -f net11.0-android --no-restore `
  -m:1 -nodeReuse:false -p:UseSharedCompilation=false `
  -p:AndroidSdkDirectory="$env:ANDROID_HOME" `
  -p:JavaSdkDirectory="$env:JAVA_HOME"
dotnet publish OneRugbyNavi2.csproj -c Release -f net11.0-android --no-restore `
  -m:1 -nodeReuse:false -p:UseSharedCompilation=false `
  -p:AndroidSdkDirectory="$env:ANDROID_HOME" `
  -p:JavaSdkDirectory="$env:JAVA_HOME"
```

Release publishを実施してAPKの実物を確認するまで、Cloud APKを端末へ移行しない。API/ABIが同じでもCloudとWindowsのDebug署名が一致するとは限らない。

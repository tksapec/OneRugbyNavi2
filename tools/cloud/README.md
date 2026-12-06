# Cloud 開発環境

## .NET MAUI 11 (Android)

Androidアプリの現行ターゲットは .NET SDK `11.0.100` / MAUI Android workload `11.0.0`（workload set `11.0.100.1`）です。Android SDK API 37.0、Build Tools 37.0.0、JDK 17を使用します。アプリの最低対応OSはAndroid 7.0 / API 24です。`global.json` がSDKを固定します。

SDK、JDK、Android SDK、NuGetキャッシュはGit管理外の `$CLOUD_TOOLING_ROOT`（既定 `/workspace/tooling`）へ置きます。セットアップはLinux x86_64、bash、curl、Python 3、tar、unzip、dpkg-deb、HTTPS接続、十分なディスク容量を前提とし、sudoやライセンスの自動承諾は行いません。

```bash
# リポジトリルートから実行
export CLOUD_TOOLING_ROOT=/workspace/tooling
bash tools/cloud/setup-maui11.sh
source tools/cloud/env-maui11.sh
bash tools/cloud/doctor-maui11.sh
```

Android SDKライセンスを受諾していない場合は、ライセンス文面を確認したうえで対話的に受諾してください。

```bash
sdkmanager --sdk_root="$ANDROID_HOME" --licenses
bash tools/cloud/setup-maui11.sh
```

プロキシ環境でAndroid SDK ManagerのJava TLS接続に失敗する場合、スクリプトは環境が提供する `HTTPS_PROXY`/`HTTP_PROXY` と `CODEX_PROXY_CERT` を利用します。証明書検証は有効のままです。証明書ファイルや認証情報をリポジトリへ置かないでください。独自JDK/SDK配置を使う場合は `CLOUD_TOOLING_ROOT` と環境変数を意図的に指定し、doctorの結果を確認してください。

```bash
source tools/cloud/env-maui11.sh
dotnet restore OneRugbyNavi2.sln
dotnet restore tests/OneRugbyNavi2.Core.Tests/OneRugbyNavi2.Core.Tests.csproj
dotnet test tests/OneRugbyNavi2.Core.Tests/OneRugbyNavi2.Core.Tests.csproj --no-restore
python3 -m unittest discover -s tests -p 'test_*.py' -v
python3 tools/validate_player_data_v2.py player-data/manifest.json
python3 tools/validate_player_catalog.py # 現在、既知の代表歴出典不足2件で終了コード1

dotnet build OneRugbyNavi2.csproj -c Debug -f net11.0-android --no-restore
dotnet build OneRugbyNavi2.csproj -c Release -f net11.0-android --no-restore
dotnet list OneRugbyNavi2.csproj package --vulnerable --include-transitive
dotnet format analyzers tests/OneRugbyNavi2.Core.Tests/OneRugbyNavi2.Core.Tests.csproj --verify-no-changes --no-restore
```

生成されたRelease APKは既定のAndroid debug証明書で署名されます。これはビルド確認用で、既存アプリの更新・配布用署名ではありません。配布には既存署名鍵と安全な配布手順が必要です。

`.NET 9` の既存ベースライン環境は `setup.sh` / `env.sh` / `doctor.sh` に残しています。MAUI 11の導入は `.NET 9` に上書きせず副次配置します。MAUI 11への移行後は、アプリのAndroid TFMが `net11.0-android` に変わっているため、.NET 9ではこのアプリをビルドできません。テスト用Core/Infrastructureは.NET 11へ更新しています。

## Cloud Codex 設定

環境構築スクリプト欄を持つCloud設定では、リポジトリのチェックアウト位置に合わせて以下を指定します。

```bash
cd /workspace/OneRugbyNavi2
bash tools/cloud/setup-maui11.sh
```

環境初期化後にインストール済みバイナリやキャッシュが保持されるとは仮定しません。`setup-maui11.sh` はSDKアーカイブのSHA-512を検証し、固定workload setからstable workloadを取得し、NuGet署名を検証します。Android SDKのAPI/Build ToolsはGoogle SDK Manager経由で導入し、Androidパッケージのリビジョンを厳密固定していません。ネットワーク、証明書、ライセンス、容量、Cloud環境の設定により失敗する場合があります。

端末・エミュレータ・`/dev/kvm` が利用できない環境では、APKのインストール、画面キャプチャ、UI自動テスト、画面サイズ/アクセシビリティ/起動性能の実機確認はできません。環境診断は実行可能なツールの有無のみを示し、実機受入試験の代替ではありません。現在の確認結果は `docs/phase0/batch-06.md` に記録しています。

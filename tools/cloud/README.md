# Cloud 開発環境 (.NET 9 ベースライン)

対象: Linux x86_64。セットアップは既存ツールを優先し、不足時に.NET SDK 9.0.318、Microsoft JDK 17.0.20.1、Android command-line tools 19.0、MAUI Android workload、Android API 35 / Build Tools 35.0.0 / platform-toolsを導入する。SDK等の取得元はMicrosoft、Google、NuGet。SDK、JDK、Android CLIのアーカイブを固定ハッシュで検証し、workloadパッケージは署名検証する。Android SDKパッケージの更新可能なリビジョンまでは固定していない。取得元の変更・廃止、証明書・ネットワーク、OSの前提により失敗する場合がある。

前提: bash、curl、Python 3 (hashlib.file_digest対応)、tar、unzip、dpkg-deb、書き込み可能な十分なディスク、各取得元へのHTTPS接続。Linux x86_64以外では動作しない。sudoは使用しない。通常はリポジトリ外の `/workspace/tooling` に配置し、バイナリやキャッシュをGitに含めない。

```bash
# リポジトリルートから。既定の /workspace/tooling を使う場合はexport不要。
export CLOUD_TOOLING_ROOT=/workspace/tooling
bash tools/cloud/setup.sh
source tools/cloud/env.sh
bash tools/cloud/doctor.sh
```

Android SDKのライセンスが未承諾の場合は、表示される条件を確認してから `source tools/cloud/env.sh; sdkmanager --sdk_root="$ANDROID_HOME" --licenses` を実行し、再度setupを実行する。setup自体はライセンスを自動承諾しない。対話不可の環境では事前に組織の適切な手続きで承諾する必要がある。SDK managerが利用できない場合は最初にsetupを実行し、生成後にライセンスを確認する。

別の場所を使うには、**新しいシェルで** `CLOUD_TOOLING_ROOT` を変更してからsetupとsourceを実行する。環境にDOTNET_ROOT、JAVA_HOME、ANDROID_HOME等が既に設定されている場合はそれらが優先される。別構成にする際は意図しない既存値を解除する。独自のJAVA_HOMEを指定した場合は、その場所に利用可能なJDKを事前に用意する。既存のアーカイブとチェックサムが異なる、または既存の.NET/JDKディレクトリが不完全な場合は上書きせず失敗するため、内容を確認して利用者が対処する。問題のある既存ファイルを自動削除しない。

```bash
source tools/cloud/env.sh
dotnet restore OneRugbyNavi2.csproj
dotnet test tests/OneRugbyNavi2.Core.Tests/OneRugbyNavi2.Core.Tests.csproj
python3 -m unittest discover -s tests -p 'test_*.py' -v
python3 tools/validate_player_data_v2.py player-data/manifest.json
python3 tools/validate_player_catalog.py # 既知の代表歴出典不足2件で非ゼロの場合あり
dotnet build OneRugbyNavi2.csproj -c Debug -f net9.0-android
dotnet build OneRugbyNavi2.csproj -c Release -f net9.0-android
dotnet list OneRugbyNavi2.csproj package --vulnerable --include-transitive
dotnet format analyzers tests/OneRugbyNavi2.Core.Tests/OneRugbyNavi2.Core.Tests.csproj --verify-no-changes --no-restore
```

## Cloud Codex設定

[Cloud環境の公式説明](https://learn.chatgpt.com/docs/cloud)では公開済み環境の設定は再利用できるが、タスクごとに作業領域は分かれる。インストールスクリプト欄を持つ環境設定なら、リポジトリのチェックアウト位置を確認した上で以下を指定する候補とする。

```bash
cd /workspace/OneRugbyNavi2
bash tools/cloud/setup.sh
```

実際の設定画面・インストールスクリプトの作業ディレクトリ・キャッシュ保持範囲は本タスクでは確認できていない。新しい環境にこれらのファイルが含まれるよう、変更をレビュー・保存した後に設定する。setupのプロセス内の環境変数は後続シェルに自動反映されないため、作業時に `source tools/cloud/env.sh` が必要。ネットワーク制限はMicrosoft、Google、NuGetの取得に必要な範囲で環境側に設定する。設定変更・公開は本タスクでは行っていない。

SDK managerのmanifest取得が失敗した場合、HTTPクライアントとJavaが同じプロキシや信頼ストアを使うとは限らない。継承したネットワーク設定を保ち、TLS検証を無効にせず、管理者向け設定とJava側の通信条件を確認する。今回の接続確認は `docs/phase0/phase0-a2.md` を参照。

この構築は既存ツールでの再実行と代替配置先からの参照を確認済み。完全に空の環境での新規ダウンロード・復元は未検証であり、再現性の保証ではない。結果とAndroid仮想デバイスの制約は `docs/phase0/phase0-a.md` を参照。

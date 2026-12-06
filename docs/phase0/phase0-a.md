# Phase 0-A 調査・引き継ぎ (条件付き、未完了)

対象 main / ef71554180084bbbecc5575c14581e7a434b8f1c。開始時の `docs/phase0/` 未追跡資料は保護し、従来の `progress.md` と `file-inventory.md` は変更しない。既存指摘 R01〜R26、SEC-001、DATA-001、ENV-001は同資料および指示書を参照し、今回再調査・修正していない。次の工程は0-B（全コード・データ・脆弱性）、0-C（OSS・技術選定）、0-D（UI/UX・設計）。

## 構成・検証

- このタスクの環境は接続中、ネットワーク設定はunrestricted。実際の永続化設定・インストールスクリプト設定は確認できていない。`/workspace/tooling/env.sh` の既存SDKを利用した。
- Linux x86_64、.NET 9.0.318、MAUI Android workload 9.0.0、Android API 35、Build Tools 35.0.0、JDK 17、ADB、Python。ストレージ空き約59 GiB、メモリ約9.7 GiB。セットアップ方法と前提は `tools/cloud/README.md` を参照。
- `bash -n tools/cloud/*.sh` 成功。既存環境とクリーンな環境変数の新シェルで `setup.sh` を実行し、再実行も成功。doctor正常系成功。存在しない配置先でdoctorは不足を表示し終了コード1。別の一時配置先からSDKへのシンボリックリンクでsetup/doctor成功。これは完全に独立したSDKインストール試験ではない。
- 今回C#・PythonテストとDebug/Releaseビルドは重複実行せず、前回の248件・10件成功、両ビルド成功（各警告2、エラー0）を再利用。APK 2件は今回 `apksigner verify` が各終了コード0だったが、各84件の `META-INF/... not protected by signature` 警告を出力。署名スキーム別の影響・配布用署名かは未評価で、署名が完全に問題ないとは判断しない。APKは外部に送信していない。
- 前回のNuGet監査と選手カタログ検証結果も再利用。未検証スクリプトは作っていない。構築はSDK等の新規取得、NuGet復元、Androidライセンス承諾、workloadインストールを隔離環境で実際に試しておらず、再現性は未確立。

## Android画面検証

ADBは存在するが接続デバイスなし、エミュレータ・システムイメージ未導入、`/dev/kvm` なし。`sdkmanager --list` は終了コード0であったが `Failed to download any source lists!` と `IO exception while downloading manifest` を報告し、利用可能なエミュレータとイメージの取得可否は確認できなかった。[Android公式](https://developer.android.com/studio/run/emulator-commandline) は `-accel off` を非サポートかつ非常に低速とし、明示的な環境変数を要すると説明している。今回、合理的な実行環境を確保できていないためヘッドレス起動やAPKインストール、スクリーンショット、タップは実施せず、GPU・UIテスト・性能も未確認。

代替候補: KVM提供のCloud環境でAndroid EmulatorとADB/UI Automator/Appium、許可後に外部デバイスサービスを評価、または画面未再現を明記してXAMLと状態遷移の静的レビューを行う。外部サービス登録やAPK送信は行わない。Appium等の実用性・費用・互換性は未検証。

## Cloud設定と引き継ぎ

[Cloud公式](https://learn.chatgpt.com/docs/cloud)は公開済み環境を再利用できる一方、タスクごとに作業領域が分かれるとしている。環境キャッシュの具体的挙動は現在の設定では未確認。環境設定から呼ぶ候補はREADMEに記載。公開や設定変更はしていない。setup後のexportを新しいシェルに引き継ぐとは仮定せず、毎回 `source tools/cloud/env.sh` を使う。

`tools/cloud/` と `docs/phase0/` は未追跡。別タスクへの自動引き継ぎ・永続性は未保証で、リポジトリからの新規チェックアウトでは失われる。次タスクは同じ作業ツリーを明示して引き継ぎ、ユーザーが内容をレビューした上で保存方法（コミット・必要ならpush等）を別途指示する必要がある。本タスクではコミット、push、PR、Actions起動をしていない。

## 正式登録しない AGENTS.md 案

```text
環境は tools/cloud/README.md を参照し、各シェルで tools/cloud/env.sh を読み込む。
既存の未コミット変更と製品・データを保護し、指示された範囲だけ変更する。
テスト・ビルドは同READMEを参照し、確認済み結果を無用に繰り返さない。
GitHub Actions、push、公開は明示許可なく実行しない。
結果は日本語で、実施・未実施、根拠、残存リスクを区別して報告する。
開発資料は docs/phase0/ を参照する。
```

## 未完了・受入条件

- 空のLinux x86_64環境で正式なライセンス承諾後、SDK/Android/workload/NuGetを構築し、同環境でdoctor、テスト、Debug/Releaseを確認する。
- Android SDK managerのmanifest取得失敗の原因を切り分け、必要な取得先へのアクセスを確認する。
- 対象Cloud環境の公開設定と、新規タスクへのファイル・環境引き継ぎを実測する。
- APKのMETA-INF署名警告を別工程で評価する。個別影響と配布用署名は未確認。

上記のためPhase 0-Aの完全な再現性確保は未完了。Phase 0-B以降の製品調査・変更は開始していない。

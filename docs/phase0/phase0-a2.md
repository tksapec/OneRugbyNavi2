# Phase 0-A2 成果保存と限定確認

2026-12-01。基準main: ef71554180084bbbecc5575c14581e7a434b8f1c。対象作業ブランチ: `codex-work/phase-0-a`。Phase 0-A成果とレビュー対象ファイル一覧、R01〜R26、SEC-001、DATA-001、ENV-001は `progress.md`、`phase0-a.md`、`file-inventory.md` を参照。0-B以降の調査・修正は行わない。

## 限定した点検

既存セットアップは `/workspace/tooling/env.sh` を直接参照せず、`CLOUD_TOOLING_ROOT` と各環境変数で配置先を変更できる。既存のSDKを優先し、不完全な.NET/JDKディレクトリとチェックサム不一致のアーカイブは保持してエラーにする。固定バージョンと検証の範囲、Androidライセンス、再実行、コマンドは `tools/cloud/README.md` 参照。存在しない独自JAVA_HOMEを指定した場合、別の場所にJDKを無駄に展開せずエラーで止めるよう修正した。

今回: スクリプト構文、独自JAVA_HOMEの異常系、差分・秘密情報・バイナリの点検。前回: C# 248件・Python 10件成功、Debug/Release成功、APK検証終了コード0だが各84件のMETA-INF警告、カタログ出典関連8件、NuGet High警告1件。前回の結果を再利用し、同じテスト・ビルド・APK検証は繰り返していない。APKの配布用署名と警告の影響は未確認。

## SDK managerの通信

前回ログは `Failed to download any source lists!` と `IO exception while downloading manifest`。今回、dl.google.comのIPv4名前解決は成功し、継承プロキシとTLS検証を有効にしたcurlで `https://dl.google.com/android/repository/repository2-1.xml` はHTTP 200、TLS検証結果0。ネットワーク方針はunrestrictedと報告され、HTTP_PROXY、HTTPS_PROXY、NO_PROXYは設定されていた（値は記録しない）。この結果はcurlの通信経路のみを示す。SDK manager/Java側のプロキシ設定、信頼ストア、対象URLや当時の状態との違いは未確定であり、DNS障害や通信制限と断定しない。無効化・迂回は行っていない。

## 次のタスクへの引き継ぎ

`origin/codex-work/phase-0-a` に保存できた場合は、そのブランチを選んで新しいCloud Codexタスクを開始し、`tools/cloud/README.md` を参照する。Cloud環境のインストールスクリプト欄が利用可能なら、チェックアウト位置を確認した上で `cd /workspace/OneRugbyNavi2` と `bash tools/cloud/setup.sh` を設定候補とし、実行シェルごとに `source tools/cloud/env.sh` を行う。設定画面、タスク間保持、クリーン環境構築と実機UIは未検証。設定変更・公開は行っていない。

Phase 0-Aは条件付き完了。空環境での再構築、SDK managerの通信原因、Cloudタスク間再現性とAndroid画面検証は未完了として保持する。未追跡のままでは新規タスクに引き継がれる保証はない。Pushできなければ、この作業ツリーを保持し、ユーザーに差分の保存手段を相談する。

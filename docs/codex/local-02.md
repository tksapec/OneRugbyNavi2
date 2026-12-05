# Local 02 — Windowsのbyte整合性対策・固定開発環境整備・統合検証
2026-12-05
開始: codex-work/local-01 / 6e68afe74d5f186fa5b08d54a33f934711872aa3
Cloud最終製品/test基準: codex-work/batch-20 / 4086ad91ff2d02b17c60303ada746d1eefc635ca
作業・保存: codex-work/local-02
main基準: ef71554180084bbbecc5575c14581e7a434b8f1c
revision11候補（読取専用）: player-data-review/2026-12-02 / 55949e0b6ac47d35fecfc2286908eed0f1d4d57c

## 0. 目的・範囲・進め方
Local01は環境診断・受入表作成のみ完了。製品/test/config/data差分なし。Windowsのbyte変換によりv2 validatorが失敗し、固定.NET/MAUI/Android SDK不足でC#検証/ビルド/APK未実施。今回、原因確認、限定的な改行対策、ユーザーが明示許可した専用開発環境への追加導入、全ローカル検証、検証APK生成、実機受入準備を一括実施する。独立作業を中間承認待ちで止めない。環境・ライセンス等の制約があれば当該項目のみ保留、可能な作業を進める。既存アプリ・データの保護を優先する。
原則GPT-6 Luna / 推論強度「低」（Low/軽）。ユーザー明示指定なしにモデルや推論強度を変更しない。確認不能なら明記。Superpowersのusing-superpowers、systematic-debugging、writing-plans、executing-plans、verification-before-completion、必要なTDD/独立レビューを適用。plugin利用不能や独立reviewer不可は理由を記録し、可能範囲を実行。不要な全体監査や全性能/coverage再計測を繰り返さない。
開始時にAGENTS.md（存在する場合）、user指示、実作業場所、status/HEAD/remote/branch/workflow、既存worktree、未コミット・未追跡変更を確認。固定開始SHAから新規隔離worktreeを使用、旧作業を破棄しない。指示書branch参照のみ。無断のreset --hard/git clean/force checkout/force pushは禁止。
参照: docs/phase0/local-01.md、local-01-acceptance.md、batch-20.md、coverage-batch-20.md、apk-artifact-license-batch-20.md、local-codex-handover.md、current-specification.md、global.json、tools/cloud/README.md、setup-maui11.sh、doctor-maui11.sh。Linux向けスクリプトをWindowsで無理に実行しない。
許可するrepo変更はbyte整合性に関する限定的.gitattributes（必要性・範囲を確認）、検証記録・環境準備/データ管理文書のみ。製品C#/XAML、既存テスト、project/SDK指定、正式選手データ/候補、manifestやshardのblob内容は変更しない。新規検証スクリプトや再現fixtureは隔離一時領域で使用し、必要な恒久自動化は別提案。データ不整合を検出しなくする変更は禁止。

## 1. ChatGPTの独立byte照合結果（確定した根拠）
GitHub APIのbase64原本から復号しSHA-256計算。以下は原本の実測。LFは各shardに1個、末尾のみ。LF→CRLF変換で候補版Local01の報告hash/sizeが完全一致した。具体的なWindows変換経路（checkout、archive展開、PowerShell等によるテキスト転送、コピー等）は未確定。git archive自体の変換と断定しない。
- revision1 product repository v2、固定Batch20 SHA: player-data/snapshots/2026-27/teams/123/c9c50f043209ed4c0db9f2de4b2199fa5545650819f2f5b5de1b52777611d581.json
  blob 3092644fdac8bbf4ea438a0174e9a2a901321826、原本123070 bytes、SHA-256 c9c50f043209ed4c0db9f2de4b2199fa5545650819f2f5b5de1b52777611d581（manifest一致）。CRLF変換123071 bytes、SHA-256 0e80e50cb3fbd941011b934d3f65d965ad0e6edd4c60af934584a31e7852fcba。
- revision11 candidate: player-data/snapshots/2026-27/teams/123/da70dc9f5a70b3a7cb8cc832f106382eda7f44d74ffc8b73b2dadfaae444a6f5.json
  blob afe6fd84318271f69d67a4367329223b9022c1d9、原本150082 bytes、SHA-256 da70dc9f5a70b3a7cb8cc832f106382eda7f44d74ffc8b73b2dadfaae444a6f5（manifest一致）。CRLF変換150083 bytes、SHA-256 e07cdbd3ad13722cb6d972a1b6454cfd7786c79cd5f3e8adb7f7713cc4189167（Local01報告と完全一致）。
v2 player-data/ はリポジトリ内配信データであり、APKに直接同梱されるv1 Resources/Raw catalogとは区別する（csproj/loader確認）。原本の該当shardが正常である証拠であり、全27 shardのvalidator成功は今回検証する。

## 2. 改行変換の原因調査と恒久対策
1) 旧Local01 worktreeを変更せず、Git config --show-origin（core.autocrlf/core.eol/core.safecrlf）、git ls-files --eol、git check-attr、global/info attributes、使用したarchive展開/PowerShellコマンド、実ファイルのraw bytesとGit blobを照合。特にPowerShell 5.1等のテキストredirection経由のbinary破損を避ける。具体的な再現ができない場合は確定したbyte差と未確定の変換段階を区別。設定全体・認証情報の出力禁止。
2) 新しい隔離worktree/temporary rootで原本byteを保った検証入力を作成。候補は固定SHAからbinary-safeなgit archive --format=tar --output=... + 正規tar展開、またはPython subprocessのstdout bytesでgit cat-file blobを取得しPath.write_bytesする方式。archive経路の前後SHAを確認。checkoutの作業ツリー内容を原本と仮定しない。元のcandidate branchや既存展開先を上書きしない。両revisionのmanifest全27 shardでbyteLength/SHAを比較してからPython v2 validatorを実行。失敗は全件特定し、manifest/ファイル名変更・validator緩和・改行正規化してからhash比較は禁止。
3) 根本対策はrepoの.gitattributesでbyte-sensitiveな配信JSONを改行変換対象から外す（例: /player-data/**/*.json -text）。Git公式 https://git-scm.com/docs/gitattributes.html を確認。LICENSES.txt等、原本byte一致が既存契約である他のファイルも確認し、必要性が成立する場合のみ個別pathの -text を追加する。広範囲のtext/CRLFルール、全ファイルrenormalize、global Git設定変更は禁止。既存blob（manifest/shard/NOTICE含む）を一切変更しない。古いcandidate branchには今回のattributesが存在しないので、固定SHAのbinary-safe展開を引き続き使用。候補branchにcommitしない。
4) .gitattributes修正後、新しい隔離checkout（core.autocrlf=trueのWindows相当とfalse、必要なら一時repo/clone内設定だけ）でgit check-attr/ls-files --eolとraw byte hashを確認し、現行product v2全shard validator成功を確認。実際の誤変換状態をvalidatorが拒否する回帰も一時fixtureで確認。staged diffとGit blobの不変性を確認。誤った改行の既存作業ファイルをstagingしない。既存の全ファイルを再checkout/上書きしない。データ管理文書にimmutable byte契約、binary-safeな候補取得手順、PowerShell注意点、今後の配信branchへのattributes導入が別承認であることを追記。

## 3. C#検証時ソースの照合
Local01で対象10ファイルを復元できなかった件: main差分ではなくBatch19 e4717992fcf6b1a5788e5fee8ba66ac5617ad4bc→Batch20 4086ad91ff2d02b17c60303ada746d1eefc635caの差分。ChatGPTが以下10個のraw Git blobでaggregate SHA-256を再計算し、Cloud記録と完全一致した。UTF-8相対path、NUL、raw blob bytes、NULをordinal sort順にhashへfeed。Windows checkout改行による相違を別扱いにする。
- Core/OneRugbyNavi2.Core/PlayerCatalogPageUpdateState.cs
- Infrastructure/OneRugbyNavi2.Infrastructure/AttendancePlanFixtureMatcher.cs
- Infrastructure/OneRugbyNavi2.Infrastructure/PlayerCatalogDistributionService.cs
- Infrastructure/OneRugbyNavi2.Infrastructure/ScheduleSqliteRepository.cs
- MatchDetailPage.cs
- PlayersPage.cs
- tests/OneRugbyNavi2.Core.Tests/AttendancePlanFixtureMatcherTests.cs
- tests/OneRugbyNavi2.Core.Tests/PlayerCatalogDistributionTests.cs
- tests/OneRugbyNavi2.Core.Tests/PlayerCatalogPageUpdateStateTests.cs
- tests/OneRugbyNavi2.Core.Tests/ScheduleSqliteRepositoryTests.cs
期待値 0f84fff2986ea37c49d426cdd5412172a063e70932e13aecd7674785e5376f09。実際の10ファイル名とraw blobを照合。固定SHAの全製品/test/data blobにLocal02で変更がないことを最終diffでも確認。

## 4. 固定開発環境の追加導入（ユーザー明示許可の範囲）
ユーザーがLocal02開始指示で明示的に「専用のローカル開発環境への追加導入を許可」とした場合に限り、この節を実施する。既存の.NET8/9、IDE、JDK、Android SDK、global/user PATH、registry、証明書、既存SDK設定を上書き/削除しない。管理者昇格・システム設定変更・ライセンス自動承諾は禁止。既存JDK17.0.16.8は適合確認の上再利用し、Java8が先に解決されないよう子プロセスだけでPATH/JAVA_HOME設定。C:空き約25.8 GiBはLocal01時点、開始時に再計測し、SDK/workload/cache/obj/APK分の必要容量を見積もる。容量不足時はユーザーファイルを削除せず必要量を報告。適切な既存ドライブに専用rootを作る場合も既存ファイルを上書きしない。
- .NET SDK 11.0.100 Windows x64を専用ユーザーroot（例 %LOCALAPPDATA%/OneRugbyNavi2/tooling/dotnet11）に副次配置。Microsoft公式ダウンロード/リリースmetadata、対象Windows x64 archiveの公開checksum（SHA-512）を確認して導入。https://learn.microsoft.com/dotnet/core/tools/dotnet-install-script を参照。公式固定版を確認できなければ導入を保留。Linux archiveのhashを流用しない。download未完/不正hashを使用しない。PATH/DOTNET_ROOT/DOTNET_CLI_HOME/NUGET_PACKAGES等は検証プロセスに限る。
- workload set 11.0.100.1、maui-android 11.0.0、MAUI package11.0.10（csproj指定）。https://learn.microsoft.com/dotnet/core/tools/dotnet-workload-install を参照。専用dotnetを明示して workload set/install versionを固定、可能な範囲でNuGet signatureと公式feedを確認。既存SDKのworkloadをupdate/repairしない。SDKやworkloadの代替版/previewへ変更しない。
- Android SDK API37（Cloud setup package platforms;android-37.0）、build-tools;37.0.0。公式SDK Manager https://developer.android.com/tools/sdkmanager で現実のpackage ID/availability/versionを確認。専用sdk_rootの公式cmdline-tools/必要packageを使用。既存SDKの必要なものを安全に再利用できる場合は重複導入を避けるが、既存packageの更新/削除はしない。platform-toolsは必要な版だけ専用環境に。公式ライセンス未受諾ならユーザー自身の確認/受諾が必要。yes pipe、AcceptAndroidSDKLicenses=trueの無断実行、ライセンスファイルの捏造、TLS/署名検証の無効化は禁止。ライセンス待ちでも独立して.NET/test/Python検証を進める。Emulator/Hyper-V/USB等の導入・設定変更は今回対象外。
- 公式パッケージが取得不能、社内ポリシー、通信、容量、署名検証等で止まった場合は、該当するURL/package/exit code/理由と必要な承認をまとめ、別ルートの非公式配布物を試さない。
- doctor相当の実測: dotnet --info/--version、workload list/--version、csproj target、JDK17実パスとversion、Android jar/build tools/apksigner/aapt/adb、実効環境。永続設定を変更していないことを確認。Windows固有の環境手順を文書化。前回の不足が解消したか明記。

## 5. 全ローカル検証・APK
環境が整った部分から進める。C# test用.NET/restoreはMAUI/Android環境が揃う前でも可能な範囲で実行。C#全suite（Cloud基準464/0/0、revision11候補integrated testあり）、Python29件基準、product revision1 v2 validatorとrevision11 candidate Python/C# validator、v1 validator（既知Hunter Paisami/Grant Williamsの代表歴出典2件、新規エラー有無）、analyzer、4プロジェクトのdirect/transitive NuGet脆弱性検査。candidateを取得できない/skipは明記。データを変更しない。過去記録を今回実績と混同しない。coverage/全性能の再計測不要。
Windows隔離fixtureで可能なR04 SQLite途中cancel/rollback、file lock/access denied、active reader等の未検証条件も必要な範囲で一括確認。実ユーザーデータ・端末は使わない。C18〜C21既存テストの回帰を確認し、実UI残件を受入表に残す。恒久コード変更が必要なら原因/最小修正案のみ報告。
Debug clean buildとsingle-node Release publish（-m:1 -nodeReuse:false -p:UseSharedCompilation=false、必要な詳細ログ）。旧bin/obj/APKを使用しない。Cloud最終APK比較値32,600,490 bytes/SHA-256 22f75551903355101a3ce48dc8e8798d616f86ba50bb0f5887e0f55a8c67ee0d。Windows成果物のhash/sizeは異なり得る。ローカル生成物の実在path、versioned copy、app/Core/Infra assembly→linked assembly→assembly-store→APK両ABIの収録を確認。com.tksapec.onerugbynavi2、1.0.0/10000、min API24、target/compile API37、arm64-v8a/x86_64、既存permission/backup除外、Debug証明書fingerprint、LICENSES原本byteとの一致（期待26425 bytes/hash146eda24abf115f7839547c6f23737cb8e4e5421c2593e42bd713ee29bf8467c）を記録。正式署名鍵の探索/利用/生成は禁止。Cloud hashと違うだけで失敗扱いしない。v1/v2 repoデータとAPK同梱物の違いを明確化。
ビルド失敗は原因調査。TFM/依存/SDK指定を下げて成功扱いしない。実行不能の検証項目と具体的原因を報告。

## 6. 実機受入準備・権限
Local01のA01〜A15受入表を引き継ぎ、ローカルAPK/端末条件・試験可能性を更新。ADB上の対象端末を非侵襲的に確認する範囲のみ。端末がない場合はUSB接続または別途承認された隔離Emulator準備の条件を提示。実機・エミュレータinstall/update、uninstall、pm clear、実データ抽出/変更、factory reset、端末設定/仮想化設定変更、WAL/電源断障害注入は禁止。既存アプリの署名不一致は削除で回避しない。Cloud debug証明書とWindows debug証明書が異なる可能性を考慮。端末API/ABI/旧APK署名・version・DB保全の確認後、別承認を受ける。実機未実施を完了扱いしない。選手データ正式採用/公開、正式署名、配布、main統合は別工程。

## 7. 成果物・Git・停止
docs/phase0/local-02.mdに原因調査、全shard/manifest byte照合、attrsの再現と回帰、C#10ファイルhash、環境導入/未導入・版/公式確認、検証exit code/件数、APK実在path/署名/由来、残件/承認事項をまとめる。local-01-acceptance.mdは履歴保持、必要に応じlocal-02-acceptance.mdを新規作成。データ管理文書/Windows環境手順のみ必要な範囲で補足。既存コード/テスト/選手データ/SDK設定差分がないことを確認。変更されたbyte-sensitiveファイルのblobは不変であることを検算。必要な成果を一度にcommit/pushする。
ユーザーが本指示を渡した場合、固定開始SHAを祖先とするcodex-work/local-02への通常commit/pushを許可。同名branchがある場合は履歴保護。main、Cloud作業branch、local-01、codex-instructions、選手データbranchを変更しない。force push/merge/PR/release/GitHub Actions起動/外部送信は禁止。workflowがpushで起動する場合は保留。秘密/鍵/個人データ/端末識別子/APK/SDK/候補player-data/巨大ログをcommitしない。git diff --check、staged check、remote SHA一致、保護branch不変、cleanを確認。
結果は日本語で、改行変換経路の確定可否、原本/checkout/候補全件検証、限定attrs変更、環境整備、全test/build/APK、未実施・必要承認、Superpowers/モデル確認可否、SHAを報告して停止する。ローカル環境不足の解消と全検証が成立してから実機受入へ進む。実機や製品修正を独断開始しない。

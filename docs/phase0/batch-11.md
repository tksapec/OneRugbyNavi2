# 統合バッチ11 実施記録

実施日: 2026-12-02。作業branch: `codex-work/batch-11`。開始SHA: `62b4b23ac5dd52e9788d8853ee23fbc220e0c55b`（Batch 10 remote tipと一致）。main tip: `ef71554180084bbbecc5575c14581e7a434b8f1c`で変更なし。Batch 11指示書SHA: `3a99840bc8adbdce6d24c9af4814df6dee2804f7`。

## 性能計測

Release構成の専用測定ハーネスを[`tools/performance/`](../../tools/performance/)に追加。検索1,446件/10倍合成、SQLite初期化・snapshot保存・旧JSON移行100/1,000件、revision11 v2同期6ケース（initial/no-change/1 shard/27 shards/oversized recovery/failure保持）を実データと合成fixtureで計測した。p50/p95/min/max、allocation、file bytes/records/request/response bytesを取得。最終値と全ケースは[`performance-batch-11.md`](performance-batch-11.md)、CSV/JSONに保存した。

代表値: 検索index再利用は1,446件で1.523ms p50/67件、10倍14,460件で16.095ms/670件。legacy JSON 1,000件移行は261.232ms p50、v2 initial 1,451件は255.809ms/3,298,072 bytes、no-changeは69.684ms/8,886 bytes、全27 shard変更は996.840ms/3,782,429 bytes。測定VMはDebian 13 x86_64・2 vCPU。Android端末/network performanceではない。

## Coverageとテスト

- C#: 404 total、404 passed、0 failed、0 skipped。`ONERUGBY_PLAYER_DATA_CANDIDATE_MANIFEST`を指定してrevision11 production integration testも実行。
- Python: 26 passed、0 failed。
- Core: 93.2% line / 78.2% branch。Infrastructure: 78.2% / 60.9%。合算84.3% / 69.4%。Cobertura集計shellを修正しpackage別値を正しく出す。
- `PlayerPositionMatcher`のalias、正規化、空値/例外条件をテスト追加。Core branch coverageは変更前から+1.8 point、合算+0.9 point。

## 仕様文書と台帳

- 作業開始時tracked Markdown 48件、Batch11で追加した分も含め現行53 Markdownを全件リスト化し、規範/歴史/計画/測定の区分と矛盾を[`spec-document-review-batch-11.md`](spec-document-review-batch-11.md)に記録。
- 新しい[`current-specification.md`](current-specification.md)を実装と照合して作成。root仕様に古いローカルSQLite、全選手profile/photo取得、独自学校集計・選手比較を現行と誤認しない注意書きを追記。`player-catalog.md`にはv1手順が歴史/compatibility用であると明記し、現行v2保守手順へ案内。
- Batch 10台帳の「84 paths」は誤りで、表の実件数78だったため冒頭を修正。Batch09の旧file-inventoryは歴史扱いを明記し、Batch10開始時点の319 tracked pathsを一意なblob SHAと分類で`file-inventory-batch-11.csv`へ保存。分類合計: product C#/XAML78、data/assets71、docs48、tests42、other/config38、platforms20、tools18、project/build4。

## 依存関係ライセンス

Android NuGet graph 123件（direct5 / transitive118）の各nuspec license metadata、copyright/project URL、cacheのlicense/notice資産をCSVへ記録。metadata識別子はMIT AND Apache-2.0 99、MIT15、Apache-2.0 4、MIT AND BSD-2-Clause AND Apache-2.0 4、SQLite license file1。metadata欠落は0件。

Release APKで`assets/LICENSES.txt`とAndroidX LICENSE assets 9件を確認。NuGet graphとAPKの各managed/native binaryを完全対応づけたbinary SBOMまでは生成しておらず、配布法務/画像権利判断とは区別。詳細: [`license-audit-batch-11.md`](license-audit-batch-11.md)とCSV。

## Build、revision 11、品質確認

- Android Debug build: 成功、0 warning / 0 error。
- Android Release publish: 成功、0 warning / 0 error。APK 32,584,106 bytes、SHA-256 `c576f5770c0023e45e7e14a0164f46c515440195218ba4448bd20eeb3f423c05`。APK analyzer: applicationId `com.tksapec.onerugbynavi2`, min API24, target API37。INTERNET/ACCESS_NETWORK_STATEとAndroidX dynamic receiver permissionのみ。Biometric permissionなし。署名検証成功、Cloud debug certificate (SHA-256 `9d840b5d4d2bac5e53a315284aef5200187a46711ff7dcd80f432ffbe0e0cb51`)、公開署名ではない。
- Python revision11 validator: valid、2026-27 revision11、1,451 players、27 shards、representative-history source gaps 0、legacy category conflict records 0。データ候補を製品branchへコピーしていない。
- `dotnet list package --vulnerable --include-transitive`: vulnerable packageなし。
- Product Debug buildでハーネス配下の生成C#がSDK default globに入る現象を検出。`OneRugbyNavi2.csproj`で`tools/**/*.cs`を除外し再ビルド。
- `git diff --check`成功。GitHub Actionsは起動していない。

## 未完了・制約

- Linux CloudにはAndroid Emulator/KVM/deviceがなく、APK install、screen capture、Appium、UI/accessibility/実機性能受入れは未実施。
- Coverage: Infrastructure 78.2% line / 60.9% branch、overall 84.3% / 69.4%。未網羅コードへの追加test候補はcoverage reportに記載。
- Release APKに含まれる各managed/native libraryと全NuGet packageの正確なbinary SBOM連結、および全upstream notice完備の法的最終判断は残る。配布前のartifact単位監査が必要。
- 端末起動・frame/draw測定、ユーザーデータbackup/restore、TalkBack/文字倍率、公式サイトのライブ反応は未測定。
- 選手データの事実編集/配信、公式画像/ロゴの権利、署名鍵/Play公開は範囲外。

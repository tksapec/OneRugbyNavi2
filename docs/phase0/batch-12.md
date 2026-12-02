# 統合バッチ12 実施記録

日付: 2026-12-02（Asia/Tokyo）
branch: `codex-work/batch-12`
開始HEAD: `2e85c0628f55153200e4f898fc96481e1334f28d`（Batch11 tipと一致）
指示書: `71985e6a08b93d3e3e24dfefb56bc9fcc5720613`
main基準: `ef71554180084bbbecc5575c14581e7a434b8f1c`（作業対象外）
revision11候補SHA: `55949e0b6ac47d35fecfc2286908eed0f1d4d57c`（読み取り専用）

## 性能原因と修正

Batch11のReleaseベンチマークを変更前baselineとして再利用し、同じSDK、VM、warmup/repetition、合成入力、revision11 manifest/response、Release configurationで変更後を測定。baselineと変更後の全ケースJSON/CSVは[`performance-batch-12.md`](performance-batch-12.md)と同ディレクトリのJSON/CSVを参照。

- v2 all-shards変更は、各shard cache missで巨大なcurrent/previous envelopeを再読込・deserialize・manifest parseすることが主な反復割当原因だった。budget protected hashesと容量をgeneration更新中に一度作り、更新直後のcache saveごとに容量を維持する。budget削除失敗時は実削除成功後にだけサイズを差し引く。active世代が参照するoversized shardも置換分をbudgetから控除し再取得可能にした。改修後は27 shard HTTP requestと3,782,429 response bytesを維持し、allocation 1,210,783,734→329,574,323 bytes (-72.8%)、p50 955.754→441.766ms。no-changeではbudget走査0回、変更世代は1回となった。
- SQLite移行は旧cacheのNormalizeCachedMatches/FindAmbiguousItemsにある全件対全件比較と日付/チームの反復処理が主な原因。team identity候補をbucket化し、既存IsSameFixtureによる最終判定を保つ。曖昧グループを誤統合しないテストを追加。1,000件移行 allocation 244,357,514→71,566,307 bytes (-70.7%)、p50 243.266→155.733ms。isolated 1,000 fixture normalizationは7.469ms / 3,022,720B。
- SQLite fixture列挿入時に各行で生成していたcommand/parameter群をカテゴリ内で再利用。公式試合ID、payload JSON、得点ペア、スケジュール優先/attendance plan分離、migration transactionとidempotencyを維持。100件移行 allocationは26,088,495→6,518,112B。
- 1 shard変更はallocationが実質同じ（+0.005%）、p50は385.073→389.158ms。initial allocationは+24.8%、oversized recoveryはallocation実質同値でp50は小幅上昇。all-shards/migration以外の改善効果は確認できない。

`GC.GetTotalAllocatedBytes`はprocess累積managed allocationでピークRAM値ではない。`dotnet-trace`は利用できず、budget scan counters、コード経路、isolated normalization benchmarkを根拠にした。Android実機のmemory/latency測定はしていない。

## 異常系テストとcoverage

- C# suite: revision11 candidate manifest指定で全406 passed / 0 failed / 0 skipped。
- Python: 26 passed / 0 failed。
- revision11 Python validator: valid、2026-27 revision11、1,451 players、27 teams/shards、representative history source gaps 0、legacy-category conflict records 0。候補データを製品branchへコピーしていない。
- Coverage: Core 93.2% line / 78.2% branch、Infrastructure 78.6% / 61.5%、合算84.4% / 69.6%。Batch11比Infrastructureは+0.4/+0.6pt、合算は+0.1/+0.2pt。70% Infrastructure branch目標は未達。高リスク低coverage候補と追加可能テストは[`coverage-batch-12.md`](coverage-batch-12.md)。
- 変更箇所は全C# tests、candidate production-distribution validator、Debug/Release build、performance harness、`git diff --check`で検証。Android Debug/Release buildは0 warning / 0 error。NuGet vulnerable packagesなし。

## APK実収録物・license照合

Release APKは31,904,036 bytes、SHA-256 `2ab5ce788d93700a65e35bd388e6d7f0969ce7a3bb2303ff9a030586a5777d7e`。application ID、min API24/target API37、arm64-v8a/x86_64、INTERNET/ACCESS_NETWORK_STATE/AndroidX dynamic receiver permission、署名検証を確認。署名はAndroid Debug certificateで公開用ではない。

APK listingは1,191 entries。34 library/notice/font/software entriesについてpath、SHA-256、component/license根拠を[`apk-artifact-sbom-batch-12.csv`](apk-artifact-sbom-batch-12.csv)に記録。SQLite native files 2件はNuGet SQLite 3.53.4 runtime targetへ一致。AndroidX license assets 9件とそのNuGet metadata、Open Sans 2 fonts/OFL-1.1、APK内`assets/LICENSES.txt`とroot noticeの同一SHAを照合。残りの.NET/Xamarin runtime native library 18件はruntime familyまで、DEX2件はaggregateまでで、assembly-level exact mappingは未完了。Batch11のNuGet graph 123 package記録は再利用。配布法務・画像/ロゴの権利判断は技術棚卸しと分離する。詳細は[`apk-artifact-license-batch-12.md`](apk-artifact-license-batch-12.md)。

## 残存事項と制約

- Cloudで継続可能: Infrastructure branch coverageとv2 one-shard/oversized時間計測の追加改善、runtime/DEX SBOM mapping、再現しやすいdelete-deniedテスト。user dataや公式データの内容変更なしで行える。
- Cloud制約: `dotnet-trace`未導入。Linux CloudにAndroid emulator/KVM/deviceはなく、インストール・画面/アクセシビリティ・起動/frame性能測定なし。
- 実機/ローカル必須: TalkBack、画面サイズ、Android 7実端末、起動/scroll測定、user backup/restoreと本番署名による更新確認。
- ユーザー/権利・データ担当: APK内ロゴ/画像の公開許諾、最終notice/法務判断、本番署名鍵と配布、player dataの事実更新。

APK、秘密情報、candidate player-dataはcommit対象外。GitHub Actionsは起動していない。mainや正式player-data branchは変更していない。

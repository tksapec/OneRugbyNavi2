# Release性能測定（Batch 11）

測定値は [`performance-batch-11.json`](performance-batch-11.json) と [`performance-batch-11.csv`](performance-batch-11.csv) に保存した。数値は各測定ケースについてwarmup後の実行サンプルから算出し、Cloud上の特定VM・Release buildの比較基準である。Android実機の性能値ではない。

## 測定方法

- `tools/performance/PerformanceHarness.csproj` を`Release`で実行。製品Core/InfrastructureをProjectReferenceし、Android UIは初期化しない。
- SDK 11.0.100、Debian 13 x86_64、2 vCPU。ウォームアップ3回、通常ケース10回、v2同期5回。p50/p95/min/maxと操作中の`GC.GetTotalAllocatedBytes`差分を保存。
- 検索は同梱カタログ1,446件と同じカタログを10回連結した合成14,460件。検索結果件数を測定ごとにassert。
- SQLiteは空schema初期化、0/100/1,000件のschedule snapshot commit、旧JSON cacheからの本番migration pathを計測。DB/WALサイズを含むファイルサイズ、移行件数を記録。
- 選手v2はrevision 11候補の27 immutable shardsをローカルHTTP handlerから供給。initial、no-change、1 shard更新、全27更新、512KiB超過shard再取得、manifest失敗後に旧世代維持を計測。インターネット送信なし。応答payload byte数とrequest countを記録。
- 各migration JSON生成/書込、初期SQLite schema作成、v2の準備同期は、意図した操作の計時区間から除外。migration反復前に観戦予定を1件（座席とprivate note付き）保存し、各移行後に同じplanが維持されることを検査。v2のfailed-updateは失敗要求のみを計測し、応答payload 0 bytes。migrationのbytesは各操作のDB/WAL file-size増分。

再現コマンド（revision 11 candidate checkoutをローカルに用意した場合）:

```sh
source tools/cloud/env-maui11.sh
dotnet run --project tools/performance/PerformanceHarness.csproj -c Release -- \
  --revision11-manifest /path/to/player-data/manifest.json \
  --output /tmp/batch11-performance.json
```

## 主な実測値

2026-12-02に取得した最終JSON/CSVの値を以下に要約する。レイテンシはms、allocationは1操作あたりbytes。

| ケース | p50 | p95 | allocation/op | 件数/通信量 |
|---|---:|---:|---:|---|
| Search index build, 1,446 | 24.371 | 34.190 | 17,510,446 | 1,446 records |
| Search 静岡, rebuilt, 1,446 | 22.924 | 31.541 | 17,942,474 | 67 matches |
| Search 静岡, reused index, 1,446 | 1.523 | 1.707 | 462,464 | 67 matches |
| Search index build, synthetic 14,460 | 255.323 | 276.340 | 174,833,328 | 14,460 records |
| Search 静岡, reused index, synthetic 14,460 | 16.095 | 18.079 | 4,593,176 | 670 matches |
| SQLite initialize, empty schema | 1.569 | 1.665 | 16,834 | 4,096 DB bytes |
| SQLite snapshot save, 100 rows | 3.043 | 4.948 | 530,755 | 100 rows; 144,016 DB/WAL bytes |
| SQLite snapshot save, 1,000 rows | 32.221 | 51.231 | 5,216,542 | 1,000 rows; 527,176 DB/WAL bytes |
| legacy JSON migration, 100 rows | 45.643 | 82.278 | 26,086,504 | 100 rows; +177,160 DB/WAL bytes |
| legacy JSON migration, 1,000 rows | 261.232 | 671.747 | 244,749,580 | 1,000 rows; +4,707,312 DB/WAL bytes |
| v2 initial revision 11 | 255.809 | 480.349 | 180,935,392 | 1,451 players; 3,298,072 response bytes |
| v2 no change | 69.684 | 162.943 | 52,594,010 | 1,451 players; 8,886 response bytes |
| v2 one shard changed | 516.992 | 632.521 | 305,855,139 | 1,451 players; 184,252 response bytes |
| v2 all 27 shards changed | 996.840 | 1180.246 | 1,210,743,477 | 1,451 players; 3,782,429 response bytes |
| v2 oversized shard recovery | 376.741 | 479.752 | 305,728,155 | 1,451 players; 159,915 response bytes |
| v2 failed update retains old generation | 0.209 | 9.517 | 4,896 | 1,451 players; 0 response bytes |

> Table values above are the 最終Release run（観戦予定保持assertionを含む）。 Synthetic workload, VM scheduling, GC and file cache affect results. Allocation is process-level GC allocation delta during the isolated measured operation, not native Android heap or peak memory. For cache-file migration, measured allocation includes JSON decode and SQLite migration, not synthetic input generation. No Android startup/frame/scroll or physical-network latency was measured.

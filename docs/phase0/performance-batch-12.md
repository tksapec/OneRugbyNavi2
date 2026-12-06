# Batch 12 性能測定・前後比較

実施日: 2026-12-02。測定環境はBatch 11と同じ.NET SDK 11.0.100 / Debian 13 x86_64 / 2 vCPU / Release、warmup 3回、通常ケース10回、v2 5回。revision 11候補はローカルHTTP handlerから配信し、外部通信なし。baselineの実測JSON/CSVと今回の全ケースJSON/CSVを同ディレクトリに保存した。

コマンド:

```sh
source tools/cloud/env-maui11.sh
dotnet run --project tools/performance/PerformanceHarness.csproj -c Release -- \
  --revision11-manifest /path/to/revision11/player-data/manifest.json \
  --output docs/phase0/performance-batch-12.json
```

`GC.GetTotalAllocatedBytes(true)`の差分は操作中の累積managed allocationであり、ピークheap/RAM/working setではない。処理外の合成入力準備と検証assertは計時・割当区間外。移行区間はlegacy JSON読込からSQLite snapshot再読込・mapまでを含む。環境のCPUスケジューリングとGCにより時間の揺れがある。値はAndroid実機性能ではない。

## 優先ケースの前後比較

| ケース | Batch 11→12 p50 ms | Batch 11→12 p95 ms | Batch 11→12 allocation B | 通信/データ | allocation差 |
|---|---:|---:|---:|---|---:|
| v2 initial revision11 | 225.834→284.237 | 311.258→438.483 | 148,231,395→185,007,754 | 27 shards、3,298,072 response bytes | +24.8% |
| v2 no-change | 69.190→75.812 | 129.036→135.509 | 52,593,731→52,594,088 | 0 shard、8,886 response bytes | +0.001% |
| v2 one shard changed | 385.073→389.158 | 415.360→480.681 | 305,859,376→305,873,992 | 1 shard、184,252 response bytes | +0.005% |
| v2 all 27 shards changed | 955.754→441.766 | 1,072.421→689.172 | 1,210,783,734→329,574,323 | 27 shard、3,782,429 response bytes | **-72.8%** |
| v2 oversized shard recovery | 379.972→391.158 | 407.258→416.204 | 305,727,763→305,736,003 | 1 shard、159,915 response bytes | +0.003% |
| v2 failed update retains old generation | 0.154→0.158 | 0.244→1.042 | 4,896→4,896 | 0 response bytes | 0% |
| legacy migration 100 rows | 50.515→28.074 | 63.300→38.766 | 26,088,495→6,509,389 | DB/WAL growth 177,160 bytes | **-75.0%** |
| legacy migration 1,000 rows | 243.266→155.733 | 622.109→448.377 | 244,357,514→71,566,307 | DB/WAL growth 4,707,312 bytes | **-70.7%** |

同じ入力、要求数、revision、fixture・検証条件を維持。v2全shardケースはp50 53.8%減、p95 35.7%減。1,000件移行はp50 36.0%減、p95 27.9%減。no-change/1-shard/oversizeはallocationが同等で、p50は小幅な揺れがある。initialのp50/allocationは今回baselineより上昇し、これら一般ケースへの改善とは見なせない。VM scheduling/GCによる時間変動と本処理コストを区別するには追加反復が必要。Android実機測定は別途必要。

## 原因とステージ根拠

- v2の全shard更新では、キャッシュmissごとに現行/前世代の最大32MiB envelopeを読込み、envelope deserializeとmanifest parseを行っていた。新しい計測カウンタは全27更新時のbudget走査を27回から1回へ減らした。今回のcaseではprotected envelope 1件、合計6,358,803 bytesを1回だけ走査した（初回更新でprevious世代が未作成のため1件）。27 HTTP shard requestsは維持した。全世代の検証、hash、manifest、ID、出典、category、revision検査は変更していない。
- budgetの累積bytesを走査ごとに再利用し、削除成功後に限って容量を減算する。失敗deleteで予算上の容量だけ減る不整合も修正。current/previous envelopeのhash保護は更新単位で作り直す。
- SQLite移行経路では、曖昧試合判定が候補ごとに全件を調べ、日付/チーム照合を何度も実行していた。fixture/team identity候補のbucketを作り、最終判定は既存`IsSameFixture`を使用する。新しいisolated 1,000件正規化ケースは7.469ms p50 / 3,022,720B allocation。入力が実際にambiguousとなる重複グループは保持するテストを追加。
- `InsertFixtureRows`は1 fixtureあたり1個のSQLite commandとparameter群を都度確保せず、categoryごとにcommand/parameterを一度作成して値を再利用する。
- migrationで既存のlegacy file retention、SQLite INSERT OR IGNORE、同期済み行優先、transaction、attendance plan独立テーブル、seat/note保持を変えていない。ハーネスの各migration後も既存plan（seatとprivate noteを含む）の保持をassertした。

`dotnet-trace`はCloud環境で利用可能な状態ではなかったため採取していない。計測カウンタとisolated normalizationケース、および実行経路のコード確認をhotspot根拠に使用した。allocation前後はprocess-level deltaであり、component単体の正確な割当計測ではない。

## その他の基準値

Search reused-index 1,446件はbaseline 1.662ms / 462,464Bに対し1.688ms / 462,464B。14,460件は17.894ms / 4,593,176Bに対し15.901ms / 4,593,176B。search index再利用は今回変更対象にせず、計測ノイズ内の差と評価。

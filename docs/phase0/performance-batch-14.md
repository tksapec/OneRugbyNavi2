# Batch 14 固定入力性能測定

## 条件と制限

既存`tools/performance` Release harnessを同じ計測対象コード状態で二度実行し、revision 11候補を同じローカル固定入力として与えた。SDKは.NET 11.0.100、同じCloud x64 / 2 logical processors、warmup 3回、通常10回、同期ケース5回、同じtemp cache、同じSQLite synthetic rows。測定中は外部HTTPを使わない。前測定と再測定のJSON/CSVをそれぞれ保存した。両runともBatch14向け削除fault-injection seamと異常系変更を入れた後に実行し、性能処理は変更していない。従ってこれは再現性をみる同条件反復比較で、性能コード変更の前後効果とは主張しない。

`allocated bytes/op`は操作中の累積managed allocationであり、peak RAMではない。p50/p95は各ケース5回または10回の分位値。Cloud CPU負荷を固定しておらず、時間の小差は因果を断定しない。`dotnet-trace`は利用できず、peak RSS、GC pause/collection、LOH per-case値は未測定。

## 主な同期・移行値

| Case | 直前測定 p50 ms / bytes | 再測定 p50 ms / bytes | 割当差 | p95直前→再測定 ms |
|---|---:|---:|---:|---:|
| initial revision11 | 241.974 / 150,375,866 | 182.882 / 147,831,011 | -1.7% | 290.001 → 271.745 |
| no-change | 57.838 / 52,595,670 | 60.835 / 52,595,083 | -0.001% | 134.178 → 109.671 |
| one shard changed | 404.547 / 283,666,763 | 345.036 / 297,950,962 | +5.0% | 569.658 → 566.556 |
| all 27 changed | 374.817 / 307,352,558 | 364.960 / 307,367,438 | +0.005% | 392.557 → 407.594 |
| oversized shard recovery | 348.126 / 283,531,928 | 343.567 / 283,526,160 | -0.002% | 453.937 → 387.080 |
| SQLite legacy JSON migration, 1,000 rows | 165.179 / 71,162,053 | 157.731 / 71,752,436 | +0.8% | 452.337 → 432.949 |

全ケースの反復値、検索/SQLite測定、通信・解析counterは[`performance-batch-14-baseline.json`](performance-batch-14-baseline.json)/CSVおよび[`performance-batch-14.json`](performance-batch-14.json)/CSVに保存した。Batch13のone-shard/oversized目標30%削減は今回の再測定でも達成せず、one-shardは直前run比5.0%増だった。処理ロジックを変えずに観測した差のため原因をコード変更と結びつけない。

## 判断

今回の変更は削除I/Oの内部注入点とテストだけで、通常の公開constructorは同じ`File.Delete`を使う。計測根拠から性能修正を正当化できないため製品同期/SQLite性能ロジックは変更していない。Batch13で確認したno-change約52.6MB、全shard再検証/serializeの残存コストを維持課題として参照する。性能だけの追加Batchや推測的再設計は提案しない。

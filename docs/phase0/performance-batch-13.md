# Batch 13 性能測定

## 条件と方法

.NET SDK 11.0.100、Debian GNU/Linux 13、x64、2 logical processors、Release。revision 11 manifestとshardはローカル固定入力を使用し、外部HTTPアクセスは行わない。warmup 3回、通常10回、v2同期5回。割当量は計測区間中の`GC.GetTotalAllocatedBytes(true)`差分であり、ピークヒープや端末RAMではない。完全な値と各反復値は[`performance-batch-13.json`](performance-batch-13.json)、CSVは[`performance-batch-13.csv`](performance-batch-13.csv)。変更前は開始SHA 35bab564116261b79a133d85e59097deb9a3f791の同じCloud環境で同じハーネスを実行した。測定前後JSON/CSVを保存した。`Detail`内の要求数、parse数、shard stage値は最後の測定反復のカウンタであり中央値ではない。時間・割当のp50/p95は全5反復に対する値。

## v2同期の比較

表の値はp50 ms / 平均managed allocation bytes/op。変更前baselineの全値は[`performance-batch-13-baseline.json`](performance-batch-13-baseline.json)とCSVに保存。

| ケース | Batch12開始時再測定 | Batch13 | 割当差 | 判定 |
|---|---:|---:|---:|---|
| initial revision 11 | 197.002 / 133,936,818 | 415.345 / 141,871,630 | +5.9% | 旧Batch12の148,231,395 bytes目安以内だが、今回の直前baselineより増加。時間は大きく変動 |
| no-change | 67.363 / 52,592,032 | 105.684 / 52,588,621 | -0.01% | 割当ほぼ同じ。時間差はCloud負荷の影響が疑われるが未分離 |
| one shard changed | 442.819 / 305,875,211 | 536.198 / 283,662,710 | -7.3% | 30%削減目標未達。p50は遅くなった |
| all 27 changed | 391.594 / 329,572,269 | 384.358 / 307,368,998 | -6.7% | Batch12の改善を維持。p50差は小さい |
| oversized shard recovery | 349.335 / 305,748,432 | 352.638 / 283,526,739 | -7.3% | 30%削減目標未達。p50はほぼ同じ |

Batch13環境では測定反復の時間ばらつきが大きい（成功したv2同期のp95はケースにより162.009–604.858 ms）。処理内容/入力/SDK/CPU数は合わせたが、Cloud CPUの同時負荷は固定できない。したがって割当差とp50は記録値として報告し、時間改善を確定とは扱わない。Batch11以前の測定値とも環境時点が異なるため直接比較しない。

## 原因と変更

初回・更新のデータ取り込みは、manifestの検査、27 shardの取得/キャッシュ確認、全shard JSON解析、全選手検査、catalog JSON生成、envelope生成・原子的保存から成る。既存処理は完成済みcatalogを一度JSON化し、そのJSONを直ちに再デシリアライズして全選手を再検査していた。またenvelope文字列をUTF-16文字列にした後でUTF-8 bytesに変換していた。

`PlayerCatalogParser.TryValidate`を追加し、既に構築済みの型付きcatalogを直接検査して二度目のカタログデシリアライズを除去した。envelopeは`SerializeToUtf8Bytes`で直接生成し、原子的保存APIへ渡す。shard stageでは処理時間、割当、JSON解析回数/bytesを測り、HTTP要求・転送bytesとbudget-envelope読み込みも既存ハーネスで記録した。

最終計測のinitial shard stageは27解析/3,289,186 bytes、12,911,384 bytes allocation。one-shard更新は27解析/3,313,523 bytes、12,804,320 bytes allocation、oversized recoveryは27解析/3,289,186 bytes、12,817,200 bytes allocation。更新時に全shardを再解析する残件は解消していない。cached catalog参照の再利用案は、公開モデルの可変性と再起動後キャッシュの信頼境界を保つ追加設計が必要なため採用しなかった。

No-changeはHTTP manifest 1件・8,886 bytes、shard要求0件で、allocationは約52.6 MBのまま。変更時はmanifest 1件、one/oversizedはshard要求1件、全変更は27件。更新後のbudget確認は1 scan、旧envelope 1件・6,358,803 bytes。全計測JSONの`Detail`に詳細値を保持する。

## 他の同条件ケース

- SQLite legacy JSON migration 1,000行: Batch12直前baseline 164.671 ms / 71,166,685 bytes、Batch13 249.589 ms / 71,509,115 bytes。割当+0.5%、時間は遅く、p95 768.714 ms。Cloud負荷を分離できず、改善したとは判断しない。
- `sqlite.snapshot.save.1000`: Batch13 98.803 ms / 3,596,809 bytes。保存後read-check、DB 527,176 bytes。
- full27 shard syncの割当はBatch12直前baselineより6.7%減。前バッチで得たBatch11比改善値は引き続き維持される範囲。

## 残件

- one-shard/oversized allocationの30%削減目標は未達。全shard再検査とenvelope読込/検証/再生成が残る。次回は信頼境界を保てる永続化設計を先に決め、旧世代の実体データとmanifestの対応を検証できる方式に限定して再検討する。
- `dotnet-trace`はCloud環境に見つからず、割当以外のGC heap/LOH/collection数やpeak RSSのケース別測定はしていない。
- p50差の確定にはCPU負荷を分離した再測定が必要。

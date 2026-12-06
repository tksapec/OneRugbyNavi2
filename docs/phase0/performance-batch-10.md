# Batch 10 性能測定

測定日: 2026-12-02 UTC環境。対象はクラウドLinux x86_64、.NET SDK 11.0.100、Debugテスト実行。実機Android測定ではない。

## 選手検索

既存の `Search_index_local_performance_measurement_for_catalog_and_synthetic_10x_catalog` を実行。現行fixture（実データのテストfixtureをローカル読込）とその10倍複製、索引構築、同一語句の5回検索を比較する。

実行ログにテスト通過と実行全体約5.9秒を確認したが、xUnitのテスト出力はdotnet testの通常loggerで収集されず、索引構築・検索個別の数値は取得できなかった。既存テストは単一試行で中央値・ばらつき・割当量を計測していない。このため数値を捏造せず、次回改善条件として再現可能なbenchmarkまたはITestOutputHelper収集方法を記録する。

## ローカルキャッシュ/DB

- revision 11の全27 shard候補をPython validatorで検証。C#本番DistributionServiceのCandidate testは成功。fixture HTTP handlerがreleaseディレクトリをローカル読みする構成で外部通信なし。各shardはchecksum検証・再利用の既存経路を通過。
- SQLite初期化・schema v2/v3 migration・WAL/fixture read/writeは既存テストが実行される。Batch 10で新規追加した性能タイマーや、旧JSON→SQLite移行のレコード数別時間/最大メモリ、差分同期のbytes/allocを測る仕組みはない。
- 取得条件の中央値、ばらつき、network request/bytes、memory allocation、I/O量はこのバッチでは計測できなかった。性能改善を計測値なしに断定しない。

## 手順

`ONERUGBY_PLAYER_DATA_CANDIDATE_MANIFEST=/tmp/onerugby-batch08-revision11/player-data/manifest.json dotnet test tests/OneRugbyNavi2.Core.Tests/OneRugbyNavi2.Core.Tests.csproj --no-restore --filter FullyQualifiedName~Search_index_local_performance_measurement_for_catalog_and_synthetic_10x_catalog --logger 'console;verbosity=normal'`

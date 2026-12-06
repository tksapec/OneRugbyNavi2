# Batch 19 テストカバレッジ

測定時点: Batch 19の修正と独立レビュー反映後。revision 11候補は検証専用の読取専用manifestとして指定した。

| 範囲 | 行カバレッジ | 分岐カバレッジ |
|---|---:|---:|
| Core + Infrastructure | 85.2% | 70.3% |
| Core | 92.9% | 77.6% |
| Infrastructure | 80.4% | 63.7% |

測定コマンドは `ONERUGBY_PLAYER_DATA_CANDIDATE_MANIFEST=/tmp/b19-player-data-review/player-data/manifest.json bash tools/cloud/coverage-maui11.sh /tmp/b19-batch19-coverage-final.xml`。同スクリプト内でC#全suiteを1回実行し、**448 passed / 0 failed / 0 skipped**。revision 11 candidate integration testを含む。Coverageは参考値で、目標達成のための追加変更はしていない。

結果は Batch 18開始SHA以降に追加したC#異常系とReplacement/Other観戦予定の一意性テストを含む。VSTestから一時ディレクトリに関するdiagnosticが表示されたが、fixture-owned `OneRugbyNavi2-tests-*` rootはテスト終了後に残らない。

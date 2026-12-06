# Batch 10 テストカバレッジ

測定日: 2026-12-02。対象: Core + Infrastructure、.NET 11。MAUI UI/Android、Pythonは対象外。

同一 `tools/cloud/coverage-maui11.sh` / dotnet-coverage 18.12.0設定を使い、基準とrevision 11ローカル候補の2通りを測定。

| 対象 | C#結果 | 行 | 分岐 |
|---|---:|---:|---:|
| revision 11候補なし | 390成功、0失敗、1スキップ | 83.8% | 67.5% |
| revision 11候補 `/tmp/onerugby-batch08-revision11/player-data/manifest.json` | 391成功、0失敗、0スキップ | 84.1% | 68.5% |

Revision 11候補ファイルは既存一時領域から読み取り専用で使用し、製品ブランチへ追加していない。比較可能なBatch 09候補測定も84.1% / 68.5%・388件成功だった。追加3テストは全て実行可能で、このローカル候補パス設定では全391件成功した。

Infrastructure分岐率70%以上、総合75%以上という指示上の目安に未達。単体テストは391件まで増加したが、branch coverageの定量目標を達成したとはしない。別packageの内訳はCobertura出力にpackage要素が記録されず、この成果物に総合値のみ記録する。

再現:

```bash
source tools/cloud/env-maui11.sh
ONERUGBY_PLAYER_DATA_CANDIDATE_MANIFEST=/tmp/onerugby-batch08-revision11/player-data/manifest.json tools/cloud/coverage-maui11.sh /tmp/onerugbynavi2-batch10-coverage-r11.xml
```

既存のテストカバレッジはコード行の実行率であり、UI、実機、パフォーマンス、データ事実正確性を保証しない。

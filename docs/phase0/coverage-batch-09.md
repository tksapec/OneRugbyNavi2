# Batch 09 テストカバレッジ

測定日: 2026-12-02（実行環境）
対象ブランチ: `codex-work/batch-09`
対象: .NET 11 / Core + Infrastructure。MAUI画面・Android固有コード・Pythonの行カバレッジは含まない。

## 結果

`ONERUGBY_PLAYER_DATA_CANDIDATE_MANIFEST=/tmp/onerugby-batch08-revision11/player-data/manifest.json tools/cloud/coverage-maui11.sh /tmp/b09-final-coverage-r11.xml` による測定。revision 11候補を使ったC#テスト全388件が成功（失敗0、スキップ0）。

| アセンブリ | 行 | 分岐 |
|---|---:|---:|
| OneRugbyNavi2.Core | 92.6% | 76.4% |
| OneRugbyNavi2.Infrastructure | 78.2% | 60.9% |
| 合計 | 84.1% | 68.5% |

.coverageツールが対象プロジェクトを計測した比率であり、アプリUI全体や実機挙動を代表しない。高い行カバレッジも動作の正しさや全境界条件を保証しない。

## 再現

`tools/cloud/coverage-maui11.sh [Cobertura出力先]` を実行する。スクリプトは .NET SDK 11.0.100 を選び、`dotnet-coverage` 18.12.0を一時ディレクトリへインストールし、Core/Infrastructureのみを計測する。NuGet依存を増やさない。SDKやツールをGitに含めない。

計測器: Microsoft `dotnet-coverage` 公式資料 https://learn.microsoft.com/dotnet/core/additional-tools/dotnet-coverage 、ソース https://github.com/microsoft/codecoverage （MIT）。Coverletは本環境のTest SDK/Microsoft.Testing.Platform構成に合わないため採用しなかった。

## 次の改善対象

Infrastructureの行78.2%・分岐60.9%が相対的に低い。日程SQLite異常系、キャンセル・タイムアウト、配信の破損manifest/shard・不正HTTP応答を優先して分岐テストを追加し、MAUI画面とAndroid固有コードはUI自動テスト/実機検証を別途整備する。

# テスト・モジュール別カバレッジ（Batch 11）

## 結果

| 対象 | line coverage | branch coverage |
|---|---:|---:|
| Core | 93.2% | 78.2% |
| Infrastructure | 78.2% | 60.9% |
| 合算 | 84.3% | 69.4% |

集計元Cobertura: `/tmp/batch11-coverage-final.xml`（一時Cloud環境の成果物）。テストは391件から404件へ増加し、`ONERUGBY_PLAYER_DATA_CANDIDATE_MANIFEST`でrevision 11 manifestを指定して全件実行した。結果は404 passed / 0 failed / 0 skipped。

## Batch 11のカバレッジ改善

`PlayerPositionMatcher`の未網羅分岐を対象に、11標準aliasと未知positionの部分一致、記号・空白の正規化、null/空position、未知positionを追加。さらにnull player/null/blank filterのArgument例外を検証した。修正はテストのみ。

追加test 13件によりBatch10の測定値(Core 92.6% lines/76.4% branches、Infrastructure 78.2%/60.9%、合算84.1%/68.5%)から、Core line/branchは+0.6/+1.8 percentage points、全体line/branchは+0.2/+0.9 points。全体branch 69.4%で、より高い網羅の余地が残る。

## 測定上の修正

`coverage-maui11.sh`はCobertura XMLの実構造`<coverage><packages><package ...>`に対して誤ってroot直下の`package`を探していたため、以前はmodule別行を出せなかった。parserを`packages`要素内に修正し、今回Core/Infrastructure別の数値を再確認した。対象はCore/Infrastructureのみで、MAUI UI、Android lifecycle、XAML、native libraryは含まない。

## 低い分岐網羅の残り

Infrastructureは60.9%。現レポートの低いclass branch-rateには`LeagueOneDatabase` 18.8%、`ScheduleCacheStore` 47.1%、`ScheduleFetcher` 59.0%、`TeamCatalogParser` 47.0%、`PlayerCatalogDistributionService` 57.1%などがある（複数classを含むtypeもある）。Coreでは`SeasonCatalog` 57.4%、`ImageBoundsValidator` 57.6%、`MatchItem` 61.1%。対象外の画面/端末動作もあり、数値だけを増やす網羅目的のテストは追加していない。

# Local 13 受入結果追補

実施日: 2026-12-06 (JST)

## Local 12手動受入についてのユーザー報告

Local 13指示書に記載された後日報告を記録する。これはCodexがLocal 12実施中に得られなかった画面hierarchy/foregroundの観測とは別の証拠である。対象はLocal 12最終APK SHA-256 `e48960fdf0939518f822d1f663cd23edba3957a935668bfd58c28e6b7c839146`。報告された5項目は合格、報告上の不合格申告はない。

| 確認項目 | 結果 | 根拠・限界 |
|---|---|---|
| その他tabへ戻ったときの復帰 | ユーザー報告: 合格 | 実行したroute、反復数、画面証跡は報告されていない。 |
| Ranking / Infoからの復帰 | ユーザー報告: 合格 | 個別routeや遷移先stackの詳細は報告されていない。 |
| 戻るボタンの操作 | ユーザー報告: 合格 | Android Backとの比較、戻り先ごとの詳細は報告されていない。 |
| 選手データ更新 | ユーザー報告: 合格 | 表示revision、選手/チーム件数、検索・絞込、通信条件は報告されていない。公開manifestの値を受入時に見た値として補わない。 |
| 既存観戦予定・お気に入りの維持 | ユーザー報告: 合格 | 保存件数、具体的な操作前後、個別データは報告されていない。 |

元の[Local 12受入記録](local-12-acceptance.md)には、その作業時点でCodexが画面取得できなかった事実と未操作項目を残す。この後日ユーザー報告は当該5項目の受入判断を更新するが、実行内容や未報告の測定値を追加せず、全A01〜A15の合格へ拡張しない。

## A01〜A15累積状態

| ID / 優先 | Local 13時点 | 累積証拠と未確認範囲 |
|---|---|---|
| A01 / P0 | 部分確認 | Local 06〜09の合成予定metadata・再表示確認と、今回の既存予定維持ユーザー報告を参照。Local 12で各metadata fieldの再表示を報告したわけではない。詳細は[Local 09](local-09-acceptance.md)、[Local 12](local-12-acceptance.md)。 |
| A02 / P0 | 部分確認 | Local 10で保持詳細のstate同期修正と自動テスト。Local 11/12で解除後の保持detail表示を実画面確認していない。既存予定の維持報告だけではstale detail動作を証明しない。[Local 10](local-10.md)、[Local 11](local-11.md)。 |
| A03 / P0 | 部分確認 | Local 08のD1/D2/D3代表試合確認を参照。全カテゴリ、同一match codeの異対戦、Replacement/Otherは未確認。[Local 08](local-08-acceptance.md)。 |
| A04 / P0 | 未実施 | 隔離Repository error injectionと前後DB比較は実施記録なし。[Local 01](local-01-acceptance.md)。 |
| A05 / P0 | 部分確認 | 通常UI再表示/オンライン更新後の保持をLocal 08/09で確認。cache-only処理とユーザーDBの直接前後比較は未確認。Local 12後日報告は既存予定維持に限る。 |
| A06 / P1 | 部分確認 | 選手一覧・検索等の旧版確認は過去記録を参照。Local 12最終APKでの更新成功はユーザー報告。更新後revision/件数、offline回復、検索・絞込後の結果は未報告。 |
| A07 / P1 | 部分確認・自動検証あり | v2 cache/rollback関係のテスト証拠はLocal 05〜10を参照。失敗配信時の最終APK実画面・端末cache rollbackは今回未確認。 |
| A08 / P1 | 部分確認 | 日付表示とlight/dark等の代表画面確認はLocal 05/08を参照。API 24、font scale拡大、全offline/recovery条件は未確認。 |
| A09 / P1 | 部分確認 | Local 09でHome/detail等の代表logo表示を確認。27チーム全て・全route/cache fallbackを確認していない。Local 12の5項目報告にlogo確認は含まれない。[Local 09](local-09-acceptance.md)。 |
| A10 / P1 | 部分確認 | Local 12後日報告はMore、Ranking/Infoの復帰と戻る操作を含む。Home/Schedule起点、全route、例外・process recreationは未確認。 |
| A11 / P1 | 未実施・別工程 | 旧版migration、backup/restore、復旧試験は実施記録なし。[Local 01](local-01-acceptance.md)。 |
| A12 / P2 | 部分確認 | Local 05/08の代表テーマ・画面確認を参照。TalkBack、font scale 1.3/1.5、複数サイズ・折返しstressは未確認。[Local 08](local-08-acceptance.md)。 |
| A13 / P2 | 部分確認 | Local 08の限定的なwarm-tab/UI観測を参照。cold start、frame/jank、peak memory等の統一条件測定は未完了。 |
| A14 / P0 | 対象APKで確認 | Local 12最終APKのpackage/version/API/ABI/署名とuser 0 installed base hash一致をCodexが記録。これはAPK identity/installの確認で、正式署名・別API実機・一般配布の承認ではない。[Local 12](local-12.md)。 |
| A15 / P1 | 未実施・別工程 | WAL/active reader/rollback/power-lossの隔離DB試験は実施記録なし。[Local 01](local-01-acceptance.md)。 |

## U03 / U05 / U06 / U07の最新状態

| 項目 | Local 13時点の状態 | 証拠区分 |
|---|---|---|
| U03 画面遷移 | 限定範囲で合格報告 | More復帰、Ranking/Info復帰、戻る操作はユーザー報告。全tab/routeの網羅や個別反復数は未報告。 |
| U05 team logo | 部分確認 | Local 09の代表画面確認と既存resolver testを参照。全team/routeを確認した事実はなく、Local 12後日報告にも含まれない。 |
| U06 保持detailの観戦予定状態同期 | コード/自動テスト修正済み、実機受入は未確認 | Local 10修正後にLocal 11/12の明示的な保持detail状態確認はない。予定・favorite維持の報告はこの状態同期と区別する。 |
| U07 More root復帰 | ユーザー報告: 合格 | Local 12最終APKに対するその他tab復帰の後日報告。直接画面証跡・反復数は未報告。 |

他の既往未確認事項は各Local記録と[release readiness](release-readiness-local-13.md)を参照する。

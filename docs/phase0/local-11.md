# Local 11 実施記録

実施日: 2026-12-05 (JST)

## 結果

作業branch `codex-work/local-11` は指定base `393c475d14c9da3a5f269766d7f77be3f2d57b8b`から作成した。指示書branch `codex-instructions` は `5f93d4f6a461502e03a7d7d21f27c0515f6641fe`を確認し、指示書blobは`2cf50b74e9519661f7e0ec76988f6dbcd5b066d4`。

既存Local10 Release APK (`com.tksapec.onerugbynavi2` 1.0.0/code 10000、min API 24、target/compile API 37、arm64-v8a/x86_64)を読み取り確認した。31,944,996 bytes、SHA-256 `2BA0CD7D6245817DD2DBF725AC8FC679F52597ED4C843E34C5A5B0CFAB9AAD35`、debug signer SHA-256 `9a1d8803e3cbb684d32692f2a246a9f8d63f17350855c405e63f56c736bfe8bc`。

指定端末は1台接続、user 0へpackageがあり、installed base APKをmemory streamでhashした結果が上記artifactと一致した。端末はawake/unlockedで、user 0アプリを前面起動した。APKの再生成、再インストール、画面設定変更、他profile操作、DB/cache直接操作はしていない。

画面取得は未成立。UIAutomatorの最小再試行は終了コード0だったが、hierarchyを返さなかった。既存のscrcpy commandはなく、Android Studioに対象windowもなかった。画面内容が読めないため、推測座標のタップ、合成予定の作成、ロゴ表示確認はせず、端末操作をそこで停止した。したがってU06/U05/U03実機回帰は今回未確認で、PASSにしていない。

## 既往結果との差分

- U06: Local10の原因調査と修正、自動state test、全C# suite、最終APK生成は既往記録を引き継ぐ。Local10最終APKの実画面回帰はLocal11でも未確認。
- U05: Local09時点の代表logo表示確認と既存mapper/resolver testを参照。resolver branch testはLow残件であり、Local11で画面再確認はできなかった。
- U03: Local08以前の指定範囲内navigation証拠を維持する。今回のMore/Home/Schedule遷移は画面未取得のため追加証拠なし。
- A01〜A15: A01/保存fieldと代表画面の過去確認はLocal09記録を参照し、今回の新規操作なし。A02保持detail同期と、U03/U05の今回最終APK確認は未完了。A14のartifact/installed bytes一致を今回も確認。A03〜A13/A15に新しい確認はない。

アプリ本体の通常受入は**手動画面確認待ち**。既存コード修正の再調査や製品変更は開始しない。A01〜A15の過去状況は[Local08受入](local-08-acceptance.md)、[Local09受入](local-09-acceptance.md)、[Local10記録](local-10.md)を参照し、未確認をPASSへ繰り上げない。

## 手動受入手順

指定端末のuser 0で、既にインストールされているLocal10最終APKを使用してください。画面上で、既存予定やお気に入りにない試合を1件選び、試験用合成予定を1件だけ操作します。既存予定は変更せず、DB/cacheには触れないでください。

1. 日程から試合詳細を開き、「観戦予定に追加」を選ぶ。「観戦予定から解除」と表示されることを確認する。
2. 詳細画面を保持したまま「その他」→「観戦予定」へ移動し、今作った予定だけを解除する。
3. 日程tabへ戻る。保持された同じ詳細が表示された場合、「確認中」の後に「観戦予定に追加」へ変わり、古い解除操作が有効なまま残らないことを確認する。日程rootへ戻る仕様なら、その事実を記録してから同じ詳細を開き直して最新状態を確認する。rootから開き直した結果は保持detail試験の成功とは区別する。
4. 可能なら手順1〜3を合計3回程度行い、各回後に作った合成予定だけを解除する。
5. 逆方向ではその他の予定一覧から同じ合成予定を追加し、日程の同じ詳細に戻って解除表示になることを確認する。詳細から解除dialogを出し、最初は「戻る」を選んで解除されないことを確認する。その後、実際に解除し「観戦予定に追加」へ変わることを確認する。
6. 合成予定がある状態でHomeの次の予定カード、その他の予定一覧、日程詳細を順に開き、各詳細でホーム・ビジター双方のlogoが表示されることを確認する。既存favoriteの表示が維持されることも確認する。
7. 必要なら合成予定にだけ座席・メモ・観戦済み・シーズンチケット状態を設定し、画面を開き直して保持されることを確認する。終了時に試験用予定だけを解除し、予定一覧に試験データが残っていないことを確認する。
8. More/Home/Scheduleのtab遷移と通常Backで、選択tabと画面内容が合っていることを確認する。

次の形式で、結果だけを返信してください。画面、XML、実fixture名、座席・メモ値、端末ID、profile名は送らないでください。

| 確認 | 合格 / 不合格 / 確認できない |
|---|---|
| U06: 解除後、保持detailが「追加」に更新 | |
| U06: 逆方向追加、解除dialog取消、実解除 | |
| U05: Home/More/Schedule詳細で両logo表示 | |
| U03: tabと画面遷移、Backの一致 | |
| 合成予定のmetadata保持、終了時の除去 | |
| 既存favoriteの維持 | |

この手動確認が終わるまで、Local10 APKの最終画面受入は未完了とする。正式配信branch、署名、選手データ/ロゴの権利確認、未確認category/source claim、main統合は別の判断事項であり、今回開始していない。

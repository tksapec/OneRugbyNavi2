# OneRugbyNavi2 現行製品仕様（2026-12-02）

この文書はコード、Android manifest、Release build設定、試験記録から確認した実装仕様をまとめる。古い提案との優先関係はこの文書に従う。確認不能な実機動作や外部公開状況は仕様上の事実とみなさない。

## 実行基盤

- .NET SDK 11.0.100、.NET MAUI 11.0.10、Androidのみを対象とする。`global.json` はSDK 11.0.100を固定。
- application id `com.tksapec.onerugbynavi2`、version 1.0.0 / 10000。Android min API 24、target/compile API 37。Release構成はarm64-v8aとx86_64。
- メイン画面、日程、チーム、選手検索、選手詳細、ランキングWebView、その他メニューは実装されている。Android通知は未実装。

## 日程・観戦予定

- 日程は公式League Oneページから取得する。季節、Division、試合区分等で分けたSQLite cacheに保存し、取得失敗時は前回保存データを維持する。partial成功もpartialとして記録する。保存値と表示日時の実機動作は別途受入確認が必要。
- `leagueone.db`はアプリに同梱する公式日程参照seed由来のデータベースで、seed更新時のみ保全付きで置換する。`schedule-user-v1.db`は別ファイルのユーザーデータベースで、日程cache（`schedule_snapshots`/`schedule_fixtures`）と観戦予定（`attendance_plans`）を別テーブルに保存する。cache削除は日程テーブルだけが対象で、観戦予定を維持する。ユーザーデータDBとsidecarはAndroid backup対象外設定だが、実端末の復元挙動は未確認。
- 公式試合IDがない試合にIDを推測生成しない。得点と終了状態の判定等、詳細は`MatchItem`/`ScheduleSemantics`とテストを参照する。

## チームと選手

- 2026-27のチーム・選手カタログを同梱する。検索は名前、チーム、ポジション、登録区分、学校/チーム歴等のカタログ項目を使う。写真キャッシュはサイズ・画像署名/bounds・content hashを検証する。
- 選手データはv2 manifest + immutable shardsでアプリ本体から独立して配信できる。固定HTTPS配信先のmanifest revision、shard hash/byte/count/schemaを検証し、完全世代だけを採用する。更新失敗では最後に有効だった世代を維持する。v1同梱/キャッシュは初回・offline fallback。
- 2026-12-02時点のrevision 11は別ブランチ候補であり、アプリ製品データへの取り込みや正式公開を意味しない。事実編集・公開手順は[`../player-data-maintenance.md`](../player-data-maintenance.md)に従う。
- 公式ランキングは許可済みLeague One WebViewで表示する。選手比較、学校別統計、選手スタッツ管理、独自ランキング/集計、プロフィール全件の自動クローリングは現行機能ではない。

## オフライン、ネットワーク、エラー状態

- 最後に正常保存された日程、チーム情報、選手カタログは通信失敗時の表示候補となる。失敗応答で正常キャッシュを空に置き換えない。
- キャッシュサイズ/破損/未対応状態を区別する実装がある。日程・チーム取得サイズ、画像、選手v1/v2データには上限と入力検証がある。すべてのAndroid端末上での復旧動作は未確認。
- Android source manifestの権限はINTERNETとACCESS_NETWORK_STATE。依存AAR由来の未使用biometric権限はmerge後に除外する。Release artifactはdebug署名であり、配布用署名ではない。

## 画面と操作

現行画面一覧・静的な操作フロー・既知の画面状態は[`batch-08.md`](batch-08.md)を参照する。画面設計の歴史案は[`../superpowers/specs/`](../superpowers/specs/)にあり、現行実装との不一致箇所はspec review ledgerに記録する。実機レイアウト、TalkBack、文字倍率、コントラスト、起動/描画時間はCloudで検証していない。

## 根拠と変更手順

- 製品の構成根拠: `OneRugbyNavi2.csproj`, `global.json`, `MauiProgram.cs`, `Platforms/Android/AndroidManifest.xml`, Core/Infrastructureの実装とテスト。
- 詳細な品質・ライセンス・性能の測定値: [`batch-11.md`](batch-11.md), [`performance-batch-11.md`](performance-batch-11.md), [`license-audit-batch-11.md`](license-audit-batch-11.md), [`coverage-batch-11.md`](coverage-batch-11.md)。Batch15のDB置換・異常系保全は[`batch-15.md`](batch-15.md)、最終SHA再検証とAPK反映は[`batch-16.md`](batch-16.md)、[`coverage-batch-16.md`](coverage-batch-16.md)、[`apk-artifact-license-batch-16.md`](apk-artifact-license-batch-16.md)、Cloud終了判定は[`cloud-completion-assessment.md`](cloud-completion-assessment.md)。
- Batch14の隔離DB/キャッシュ保全・異常系証拠、現行coverage、fixed-input性能反復、APK artifact hashの再確認は[`batch-14.md`](batch-14.md)と[`coverage-batch-14.md`](coverage-batch-14.md)、[`performance-batch-14.md`](performance-batch-14.md)、[`apk-artifact-license-batch-14.md`](apk-artifact-license-batch-14.md)を参照。これらのCloud結果は実機/restore/release受入の事実を追加しない。
- 古い要望/採否/変更履歴は[`../../OneRugbyNavi2_SPECIFICATION_UPDATED.md`](../../OneRugbyNavi2_SPECIFICATION_UPDATED.md)に保持する。古い章だけに書かれた将来案は現行機能ではない。
- DBファイルとcache削除範囲の訂正・Batch17確認は[`batch-17.md`](batch-17.md)を参照。過去Batch記録は当時の履歴として保持する。

## Batch 19の確認事項（2026-12-05）

- 日程のSQLite内部行キーは重複行を区別する保存専用キーであり、公式MatchId/MatchCodeを合成・変更しない。観戦予定操作の一意性判定はD1/D2/D3/Replacement/Other全カテゴリを使う。
- カタログ同期は保護世代とcache予算を区別し、commit後cleanupの失敗を確定済みgenerationの更新失敗として誤報しない。詳細と検証限界は[`batch-19.md`](batch-19.md)を参照。
- Batch19 Cloud APKは確認用debug署名であり、実機/アクセシビリティ受入・正式署名・配布承認を意味しない。

## Batch 20の確認事項（2026-12-05）

- 公式IDのない観戦予定はmatch codeだけで現在の日程行へ自動照合しない。同一season/category、同一code、home/awayの一致を確認し、codeがない場合はdate/kickoff/team pairを照合する。公式IDがある場合は同一IDを優先して日程変更を追跡する。既存PlanKey・DB schemaは変更せず、意味の一致と更新時刻を確認した条件付きrefresh/removeを行う。曖昧・不一致・DBエラー時には操作を停止する。実画面と実端末DBは未確認。
- 選手更新処理の進行状態は初回読込と画面表示状態から独立している。画面非表示時に共有更新をcancelせず、UI更新は再表示後にまとめて適用する。
- v2 catalog cacheのnull category definition、null legacy codes、null season listはcache-invalidとして扱い、valid previous generationへのfallbackを許可する。
- Cloud限定のBatch20結果、未解決範囲、coverage、Release APK系譜は[`batch-20.md`](batch-20.md)、[`coverage-batch-20.md`](coverage-batch-20.md)、[`apk-artifact-license-batch-20.md`](apk-artifact-license-batch-20.md)を参照。実機受入・正式署名・配布承認を意味しない。

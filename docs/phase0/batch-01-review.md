# 統合バッチ01: レビュー途中記録

基準 8dc014673ec34009cc1e29d360188b63240cc67e。網羅的レビューは未完了。既存の `progress.md` のR01〜R26と `file-inventory.md` の確認状況を引き継ぐ。未確認を確認済みに変更していない。

| ID | 優先度 | 根拠・条件・影響 | 確認方法と次の対応 |
|---|---|---|---|
| R13 | P1 | ScheduleViewModel.cs の SortMatches は今後・過去フィルターで日付だけをソートし、同日内は入力順のまま。 | 同日の異なる時刻・未定・同時刻について回帰テストを追加し、今後は時刻昇順、過去は時刻降順、時刻未定は同日の末尾、同時刻は入力順を維持する。 |
| R16 | P0候補・条件付き | ScheduleFetcher.cs IsSameFixture は異なるIDを拒否せず、同チーム同日または同節で一致し得る。公式ID名前空間の同一性未確認。 | ID生成元と異なるカテゴリ、延期の実データを確認後、合成例と移行影響を検証。根拠不足につき実装修正保留。 |
| R17 | P0候補・条件付き | ScheduleFetcher.cs ApplyLiveDetails とキャッシュ補完は片側ずつ得点を更新する。片側欠損時に異なる取得時点を混ぜ得る。 | 片側欠損・0点・状態変化・訂正のフィクスチャと取得元仕様を確認し、ペア単位の更新へ移行する。 |
| R18 | P0候補・条件付き | MatchItem.cs IsCompleted は進行中以外で両得点があれば終了扱いにする。中止・延期と両得点が併存する場合の優先順位に疑義。 | 公式の中止・延期・訂正の実例と回帰テストが必要。 |
| R04 | P1・条件付き | MatchDetailPage.cs AddToCalendarAsync は端末ローカルのオフセットを使うDateTimeOffset変換。 | 日本と海外の端末、未定時刻、日付境界を試験。JST変換だけでなく画面のフィルター時間との一貫性も設計する。 |
| SEC-001 | P0候補 | [GHSA-2m69-gcr7-jv3q](https://github.com/advisories/GHSA-2m69-gcr7-jv3q): SQLite 3.50.2より前の集約項数処理でメモリ破損。NuGet監査はAndroid SQLitePCLRaw 2.1.10を検出。 | LeagueOneDatabase.csは固定SELECTと設定値パラメータ化が主体であり、外部任意SQLが渡る経路は確認できていない。悪用不能の証明ではない。SQLite本体の3.50.2とNuGetのバージョンは別物。修正版ネイティブ実体、ABI、RID、ライセンス、Microsoft.Data.Sqliteとの互換性を次段階で確認し、DB移行・実機・脆弱性監査を実施する。advisoryは該当NuGetのpatched versionをNoneとしている。 |
| DATA-001 | P1・未完了 | 既存検証は代表歴の出典不足8件。代表歴の真偽やデータそのものの誤りを示すものではない。 | 本文の選手一覧を一次資料に照合して出典の対象フィールドと代表区分を確認し、現行データは変更しない。 |

## DATA-001 現在値と確認

| playerId | 現在の代表歴 | 一次資料確認 |
|---|---|---|
| leagueone-124-13737 | ニュージーランドU20 | 未確認 |
| leagueone-124-13738 | オーストラリア代表 35 | [Rugby Australia](https://www.rugby.com.au/players/hunter-paisami/2048) は代表選出を確認。35の時点・根拠は未確認。 |
| leagueone-125-james.html | アイルランド、マオリ・オールブラックス | [Irish Rugby](https://www.irishrugby.ie/2017/03/06/leinster-complete-signing-of-maori-all-black-lowe) と [2026年代表メンバー](https://www.irishrugby.ie/2026/01/21/farrell-names-ireland-squad-for-2026-guinness-mens-six-nations) に記載。 |
| leagueone-127-grant_williams | 南アフリカ 28 | 未確認 |
| leagueone-127-george_bridge | ニュージーランド 19、U20 | [All Blacks](https://www.allblacks.com/news/george-bridge-signs-with-montpellier) は2022年時点19試合とU20を記載。 |
| leagueone-128-malakye_enasio | オーストラリアU20 | [World Rugby U20](https://www.world.rugby/u20/en/teams/australia/squad) に選手名。 |
| rugbydb-132-26533 | オーストラリアU20 | [NSW Waratahs](https://waratahs.rugby/players/jack-bowen/2165) は2023年U20を記載。 |
| leagueone-127-dominic-ropeti | ニュージーランドU20 | 未確認 |

確認日: 2026-12-01。確認済み5件も既存catalogのsourceフィールドへの追加可否と正確な経歴全体は未確認。他3件は一次資料を継続調査し、出典未確認項目は削除・保留を含めて人手レビューする。

## 残作業

未確認ファイルのレビュー、R16〜R18の再現、SEC-001のSQLite実体・RID・ライセンス、8選手全員の一次資料、旧仕様との全機能照合は未完了。代表選手の現行データ、パッケージ、DBは変更しない。前回の248件・10件成功、Debug/Release警告各2件をベースラインとして再利用する。

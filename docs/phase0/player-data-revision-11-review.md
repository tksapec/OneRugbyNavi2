# player-data revision 11 受入検証

検証日: 2026-12-02 (UTC)

## 対象と取り扱い

- 読み取り専用対象: `player-data-review/2026-12-02` commit `55949e0b6ac47d35fecfc2286908eed0f1d4d57c` (parent `0ea327846e88135100ca3c3a20a8a9ca17854517`)、manifest revision 11、season `2026-27`。
- 候補データは一時領域 `/tmp/onerugby-batch08-revision11/player-data` から読み、製品ブランチへコピー・マージしていない。
- 対象commitのparentはrevision 10 / 1,451人。revision 10→11差分は`manifest.json`とteam149の不変snapshot内容ハッシュ訂正の2ファイルで、revision自体では人物情報の追加・変更なし。製品ブランチのbundled v1 catalog 1,446人との比較では、revision11に5人が追加された状態（追加5/削除0）を確認した。

## 検証結果

1. `python3 tools/validate_player_data_v2.py /tmp/onerugby-batch08-revision11/player-data/manifest.json` — exit 0。validator出力: `Valid v2 release: season=2026-27 revision=11 players=1451 teams=27 shards=27`。
2. manifest記載の27 shard全てを実バイト列からSHA-256とbyteLengthで照合。全27件一致。player ID重複0、登録済みLeague One ID重複0、外部ID不整合0。team149の訂正対象 `snapshots/2026-27/teams/149/13daf73a3888cb3eb2516386b470ffa064d033075ca65587765fdb3c2eb6fc8f.json` は144,097 bytes、SHA-256 `13daf73a3888cb3eb2516386b470ffa064d033075ca65587765fdb3c2eb6fc8f` でmanifestと一致。
3. 当季の確認カテゴリ集計: A-1 1,048、A-2 156、B 124、C 53。カテゴリ未確認70。representativeHistory出典不足0、legacyカテゴリ競合0。カテゴリ値と出典が正しい事実を意味するものではなく、出典の内容・個別選手事実の独立した一次資料検証は別作業。
4. `tools/update_player_data_v2.py` のローカル更新ゲートを、team123の既存データと同一内容の置換を使う一時ドラフトで実行。exit 0、revision 11→12、shard 27→27、差分0、representative-history source gaps=0、legacy conflict records=0。出力は一時領域のみで破棄し、公開・Git操作はしていない。
5. C#実製品の `PlayerCatalogDistributionService` と `TeamCatalogFetcher` を使う `CandidateRevision11LoadsThroughProductionDistributionService` を、候補manifestの環境変数を設定して実行。C#全テスト366件の一部として成功（skipped 0）。manifest・全shard検証後にrevision 11 / 1,451人を読み込み、27チームを同季カタログとして返した。異季、欠けたdivision、競合データを完全扱いしない合成テストも通過。
6. team149のSHA訂正はcommit差分と実ファイルで再照合した。candidate comparisonでは旧v1から5人追加、削除0、代表歴2人分の値が更新されている。これらは機械的な差分であり、実在・履歴の事実確認とは区別する。

## 既知の旧v1検証結果

既存の `python3 tools/validate_player_catalog.py` はrevision11の検証器ではない。製品ブランチ内のlegacy v1カタログ1,446人/27チーム/7,492 sourcesを走査し、ハンター・パイサミ、グラント・ウィリアムズの代表歴出典不足2件でexit 1となる既知結果を確認した。revision11のv2検証成功と混同しない。v2候補では代表歴出典不足0だが、source記載が正しいキャップ数まで証明するものではない。

## 技術判定と保留

構造・整合性・配信コード受入れ・公開ゲートの自動判定は合格。ただしChatGPTによる選手情報の個別事実確認が本リリース工程であるため、本作業は正式公開の承認ではない。未確認70人のカテゴリ調査、代表歴の根拠内容、移籍・所属・学校等の真偽はデータ担当の確認対象。候補データそのものは本ブランチのcommitに含めない。

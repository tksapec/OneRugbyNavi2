# 選手データ更新・公開手順（ChatGPT担当）

選手情報の調査・編集・公開は、ユーザーから依頼または明示承認を得たChatGPTが担当する。Codexは配信クライアント、スキーマ、変換・検証ツールを保守する。アプリはHTTPSの固定先 `https://raw.githubusercontent.com/tksapec/OneRugbyNavi2/player-data/player-data/manifest.json` を読み、公開後のデータ変更でAPKを再ビルドしない。初回移行中またはv2配信先が未公開のときはv1同梱・既存v1キャッシュを使う。正常なv2キャッシュをv1へ戻さない。

## 現在の公開状態（2026-12-06）

- GitHub `player-data` branch HEAD: `e8af3cf1eff1c8ce66538f4b62bcbbac655eed56`。このbranchとmanifestは読取確認のみで、今回変更していない。
- 公開raw manifestはHTTP 200。SHA-256 `3921d57e6bf2936278e983bd9a976c7e7253b4de8d249809b11a39b1d1f2ec87`。format/schema v2、revision 11、season 2026-27、1,451 players、27 teams / 27 shards、参照shard合計3,289,186 bytes。
- これは公開配信branchの状態であり、OneRugbyNavi2開発branch内の`player-data/` migration candidateとは別のtree。Local12開始treeのcandidateはrevision 1、1,446 players、27 teams / 27 shards、2,682,998 bytesだった。今後の更新sourceとして、確認前に開発repo側の`player-data/`を使用しない。
- Local13の指示書に記載されたユーザー報告では、Local12最終APKで通常の選手データ更新が合格。画面上で確認したrevision、件数、検索結果は報告されていないため、manifestの集計値をその手動観測値として扱わない。
- revision 11のカテゴリ記録は1,451件中1,381件が公式確認、70件が未確認。以前からの2件のsource-field不足、個別の選手事実・出典適合性、選手データとlogo assetの再配布権/帰属は未解決。内訳は[revision 11 review](phase0/player-data-revision-11-review.md)を参照する。配信branchに存在することや更新成功報告は事実・権利の承認を意味しない。

### 次回の更新（revision 12以降）

1. ユーザーの対象/承認を得た後、更新開始時点の`player-data` branch HEADを読み直し、そのHEADに対応したrevision 11以降の公開snapshotを専用の新しい作業ディレクトリへ用意する。OneRugbyNavi2 app repoの`player-data/` candidateやbundled v1を現行公開sourceと混同しない。
2. 変更対象をseason/team/選手単位に限定し、公式リーグ・team・協会資料が直接支持するfieldだけを更新する。永続playerId、team history、季節別categoryとsource statusを保持し、未確認/競合を推測補完しない。既存shardは直接上書きせず、移籍では旧・新team両方のreplacement shardを用意する。
3. `tools/update_player_data_v2.py`へ現行公開snapshotを`--source`で渡し、新規・未作成の`--output`先と各`--changed-shard`を指定する。ツールはsource revisionに1加算してdraftを生成し、sourceを直接変更しない。同じ内容のshardはSHA path/bytesを保持する。未解決のrepresentative-history source gapまたはlegacy conflictが残る場合、ツールはdraftを出して終了code 2にするため、公開ゲートを解決せずに通過扱いしない。
4. `tools/validate_player_data_v2.py`でdraft manifestの全参照shard、schema、hash/byteLength/playerCount、重複ID、season/team定義、category/source statusを検証する。公開前にmanifest・shard差分と根拠をレビューし、必要なdata-specific integration testも実行する。`.gitattributes`は`/player-data/**/*.json -text`でnewline変換を抑止しているため、manifest/immutable shardの正確なbytes/hashを維持する。更新同日の複数修正もrevisionをさらに増やし、公開済みrevisionを書き換えない。
5. 公開の直前に`player-data` branch HEADを再読込し、そのHEADを親とする一つのcommitにmanifestと新規不変shardをまとめる。`update_ref(expected_sha=<再読込HEAD>, force=false)`で比較更新し、競合時は上書きせず最新snapshotからやり直す。公開依頼/権利承認前のGitHub writeは禁止。
6. 更新後はraw manifestと変更shardをGETし、revision、SHA-256、byteLength、playerCountを照合する。通常のapp内更新を確認し、更新失敗時は有効な旧世代を維持する。選手データ更新だけではAPK再build、再install、Actions起動を必要としない。

## 情報の確認と登録

1. 更新対象の季節・チーム・選手を限定し、現行 `player-data/manifest.json` と対象の不変シャードをGitHub連携から取得する。既存 `playerId` を維持し、移籍・退団・復帰で人物IDを作り直さない。League One ID等の提供元IDは `externalIds` に分ける。
2. まず該当季のリーグ・所属チーム公式名簿と加入/退団/登録発表を確認する。代表歴は協会・World Rugby等の公式記録、経歴は学校・所属クラブ公式を優先する。RugbyDB、ラグビーリパブリック、J SPORTS、ラグビージャパン365、ESPN等の二次資料は個別ページの発行者・適用季・本人同定・直接の記載を確認して補完に使う。Wikipedia等は発見・補完用とし、根拠が直接支持する範囲だけ登録する。
3. 各フィールドの `sources` に発行者、HTTPS URL、確認日、支持フィールドを記録する。カテゴリ出典はカテゴリ記録の `sources` に持たせ、公式確認/二次資料/未確認/競合を区別する。新加入発表時点と後日の公式登録を混同しない。意見が割れたら競合のまま保持する。
4. 登録カテゴリは対象シーズンの明示資料から転記する。国籍、出生地、名前、学校、代表歴、在日期間から推定しない。2026-27以降の定義はマニフェストの季節別 `categoryDefinitions` を参照し、旧カテゴリAをA-1/A-2へ変換しない。現季の旧Aレコードは旧データ移行の競合として保持し、確認済み区分に見せない。
5. 加入/移籍では現在の所属を更新し、以前の所属を `teamHistory` に残す。確認済みの日付だけ `validFrom`/`validTo` と履歴へ記録する。シーズンしか根拠がない場合は季節だけを記録する。公式ページから消えただけでは退団と断定しない。退団等を明示資料で確認できた場合は `lifecycleStatus` を記録し、選手記録をarchiveシャードへ移す。現所属不明を架空チームで代用しない。
6. 写真や記事本文を取り込まない。二次資料の利用条件を守る。資格・所属・代表数などの未確認値は空のままにする。

## 生成・検証

作業コピーで変更対象のシャードだけを編集し、同じ内容を既存のSHAパスへ上書きしない。生成器は元v1 JSONを初期v2移行する用途にも使える。次季以降は、対象シーズンの公式チームID・名称・Divisionを記したJSON配列を用意し、`--season-teams` で明示的に渡す。

```sh
python3 tools/migrate_player_catalog_v2.py --revision 1 --output player-data
python3 tools/validate_player_data_v2.py player-data/manifest.json
python3 -m unittest discover -s tests -p 'test_*.py' -v
```

データ更新では変更した全選手シャードに対するSHA-256・UTF-8バイト数・人数を更新し、整数 `revision` を必ず増やす。同日の複数修正もrevisionで順序付けする。updatedAtUtcを未来日にしたり、revisionを下げたり、同revisionの内容を変えたりしない。全シャード・マニフェストを一時ディレクトリで検証し、選手ID・提供元IDの重複、チーム定義との不整合、季節・区分定義、全選手件数、根拠メタデータ、全シャードのハッシュを確認する。

この段階の検証は `python3 tools/validate_player_data_v2.py player-data/manifest.json` を使う。チーム別の現所属数・公式確認・二次資料・未確認・競合数を出力する。数の減少だけで違反と断定しない。大きな構成変更、同一季チーム消失、根拠が不明なカテゴリ変更、既知の未解決カタログエラーが残る場合は公開を保留してユーザーへ状況を示す。

既存v2公開版を基にしたチーム単位のローカル更新案は `tools/update_player_data_v2.py` で作る。編集済みシャードは `season`、`teamId`（archiveなら省略）、`players` を含むJSON。移籍では旧所属と新所属の双方のシャードを渡す。元ディレクトリは変更せず、出力先は新しいパスにする。

```sh
python3 tools/update_player_data_v2.py \
  --source player-data \
  --output /tmp/player-data-draft \
  --changed-shard /tmp/team-123.json \
  --changed-shard /tmp/team-124.json # 移籍などで複数対象がある場合
python3 tools/validate_player_data_v2.py /tmp/player-data-draft/manifest.json
```

このツールは新しい整数revisionと単調増加するUTC時刻で全世代を検証し、加入/削除・移籍・カテゴリ・確認状態の件数を出す。内容が同じシャードは同じSHAパス/バイト列を維持する。代表歴の根拠がない記録とlegacy区分の競合を公開ゲートの未解決数として報告し、該当が残る場合はドラフトを作成した上で終了コード2を返す。GitやGitHubへの書き込みは行わない。

## GitHubへの安全な公開

正式公開先は `player-data` ブランチだけ。ユーザーの依頼または明示承認がない公開は行わない。GitHub連携では公開直前にブランチHEADを読む。変更した不変シャードとmanifestをGitHub APIの `create_blob` / `create_tree` / `create_commit` で一つのコミットにまとめる。treeは取得したHEADを親にして全変更を含め、`update_ref(expected_sha=<取得SHA>, force=false)` で比較更新する。競合したらrefを上書きせず、最新manifest/シャードを読み直してやり直す。古いシャードは履歴・復旧用に残す。

公開後はraw URLからmanifestと変更シャードを再取得し、revision・SHA-256・バイト数・件数を比較する。データ更新にAPKビルドやGitHub Actionsは不要。ChatGPTは公式根拠の確認が終わっていないデータを公開しない。トークン、鍵、個人データ、APKは保存しない。

## アプリrepo内の初期candidateの位置づけ（履歴）

`player-data/`のアプリrepo内migration candidateはLocal12開始treeでrevision 1 / 1,446件で、公開branchの現在revision 11とは別の古い作業用生成物である。これは既存1,446件を機械的にチーム別へ変換した移行候補で、選手の氏名、所属、経歴、身体情報等を調査・修正・追加したものではない。既存出典が登録カテゴリを明示していない記録は未確認とし、2026-27の旧Aはカテゴリ値を保持したまま競合として隔離する。Phase 0/BATCH-02時点から残る2件の出典不足は解決扱いにせず、全件のカテゴリ確認とともにChatGPTの依頼作業へ引き継ぐ。次回の更新sourceは必ず更新開始時点の公開`player-data` branch snapshotから作成する。

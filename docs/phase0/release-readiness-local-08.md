# Local 08 リリース準備判定

判定日: 2026-12-05 (JST)
判定: **リリース不可**。本資料は状態確認と次のゲートの整理であり、配信・署名・main変更の承認ではない。

## 確認済み

| 項目 | 証拠 | 評価 |
|---|---|---|
| Local07 APK | 32,620,970 bytes、SHA-256 `B3658C588AE60378340E34E38B5B331877610CE77D383C429496AA609767DA2F`。installed user0 baseともhash一致。 | 同じdebug APKでの今回UI受入は可能。正式配布物ではない。 |
| 候補revision 11 | `player-data-review/2026-12-02` @ `55949e0b6ac47d35fecfc2286908eed0f1d4d57c`。manifest SHA-256 `3921D57E6BF2936278E983BD9A976C7E7253B4DE8D249809B11A39B1D1F2EC87`。全27 shardの長さ/hash照合成功。1,451選手、27チーム。Python v2 validator成功、representative-history source gap 0、legacy conflict 0。限定C# validator integration 1 passed。 | データ構造とproduction validator経路の証拠。各選手の現行事実・個別出典・使用許諾は別途確認が必要。70選手にcurrent-season registration rowがない。 |
| 公開先 | 現行codeのv2 RawBaseはGitHub `player-data` branch配下。`origin`に正式`player-data` branchなし。raw manifest URLのHEADはHTTP 404。 | ユーザー向けv2取得をrelease gateとして成立させられない。 |
| mainのcatalog | main SHA `ef71554180084bbbecc5575c14581e7a434b8f1c` にv2 manifestなし。main v1 manifestは`Resources/Raw/league-one-players-2026-27.json`を指す。main v1 catalog archive SHA-256 `19D80770D62135B023534CD07BED7B6615434DC9B05D33331CD25AC4E51F852D`、1,446人。Local05記録では改訂日2026-11-22、Local worktree bundleには2026-12-01の保留変更あり。 | 公開v1と保留中のアプリ同梱データが一致しない。main上の実データ/validatorを固定した再照合が必要。 |
| main validator再実行 | mainのvalidator/normalizer/SeasonCatalog/dataを隔離展開しvalidator実行。exit 1、representativeHistory source claim不足8、warning 0。 | 旧Local05記録の「既知2件」と不一致。対象版/validatorの差を特定して解消するまでv1のデータ品質gateは未完了。今回mainやデータは変更していない。 |
| 候補v2と個別品質 | candidate validatorはsource gaps 0、legacy conflict 0。 | 70行なしの理由を含む記録個々の正確性、網羅性、出典の適切さ、再配布権を人が承認していない。自動validator合格だけで正式公開不可。 |
| 署名・version | 現APKはdebug signer fingerprint `9a1d8803e3cbb684d32692f2a246a9f8d63f17350855c405e63f56c736bfe8bc`、version 1.0.0/code10000。既存debug keystore hashを確認、生成・変更なし。 | 正式署名鍵が未指定。debug鍵のまま配布できない。正式署名への切替は既存install/update互換性を含む別の署名計画が必要。正式鍵を用意・探索・共有していない。 |
| 受入・統合 | Local07の512 passとskip1、今回skip test 1 passは別実行。Local08の端末結果・制限は[local-08-acceptance.md](local-08-acceptance.md)。 | 513件分の成功証拠は得たが、Local08全suite再実行ではない。全A01-A15が合格したものではない。 |

## Blocking / 承認待ち

1. **配信経路**: 正式v2配信branchとmanifest/shardのimmutable raw URLがない。正式データ承認後、branch/commit/URLを決定し、公開前に全byte hash/HTTPS/raw応答/cache更新/rollback安全性を確認する必要がある。Local08では作成・公開しない。
2. **選手データ品質と権利**: revision 11の個別事実、出典、current season registration rowなし70名の扱い、利用・再配布権、NOTICE/帰属を責任者が承認する必要がある。main v1でvalidatorが報告した8件と過去記録2件の不一致も対象SHAで調整する。
3. **main統合**: 現在のmain基準との差分・関連PR/branchの完成状態をレビューし、保護branch policyに従うテスト・実機根拠・レビュー・owner承認を揃える。Local08はPR作成/mergeをしていない。
4. **正式署名と版管理**: 正式署名鍵の所有者・保管・署名環境を別途決定し、debug→正式署名の更新可否/不一致時の既存install保護、version code/name、API/ABI対応、LICENSES/NOTICEをrelease artifactに対し検証する。既存アプリ削除を移行策として提案しない。
5. **未完了受入**: [受入表](local-08-acceptance.md)に残るfont scaling/TalkBack/オフライン、logo route疑義、failure/cache、migration/backup、WAL/rollback/API24を、必要度別に隔離fixtureまたは対応端末で一括して解消する。通常端末で故障注入・個人設定変更は行わない。

## 次の一工程

データ所有者・配布担当・アプリownerが同席するrelease-candidate gateを一度に準備する: (a) v2候補revision/個別ソース/権利を承認、(b) main v1 8件と過去2件の差を説明、(c) immutable配信branch/URLとrollback計画を指定、(d) main統合差分と残存受入を承認、(e) 正式署名/版管理/NOTICE手順を指定する。その確定後にだけ、許可済みの候補を用いた統合・配信後検証・署名済みrelease acceptanceへ進む。上記の所有者判断がない間は公開・release不可。

## 行っていないこと

main、`player-data`、候補branch、配信URL、選手manifest/shards、データベース、署名、version、PR、release、workflow/repository settingsを変更していない。GitHub Actionsを実行していない。候補ファイルやAPKをcommit/外部送信していない。

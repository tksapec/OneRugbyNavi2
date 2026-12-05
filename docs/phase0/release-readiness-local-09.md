# Local 09 リリース準備・選手catalog差異調査

判定日: 2026-12-05 (JST)
判定: **正式リリース不可**。この資料は検証結果と判断に必要な残件を整理するもので、main統合、正式データ公開、署名、releaseの承認ではない。

## v1 catalogの「8件 / 2件」差異

固定比較対象はmain `ef71554180084bbbecc5575c14581e7a434b8f1` とLocal08 `cd6bdece1e9edf91d2755f5db705cb6a960866dc`。各treeから`core.autocrlf=false`のGit archiveで隔離展開し、validatorのROOT既定配置と`SeasonCatalog`依存をそれぞれ維持した。両validatorで各v1 catalogを交差実行できた。manifestはいずれもformatVersion 1で同じcatalogPath・同じGit blob。Normalizerも同一blobだった。

| 入力 | Git blob | byte length |
|---|---|---:|
| main `Resources/Raw/league-one-players-2026-27.json` | `7c6c49386245f44550c17b0e2acfbc8d6dfe45c5` | 4,132,735 |
| Local08 同catalog path | `80c5da0fad2dd2330d84f50de61fa0a12100f70c` | 4,134,639 |
| 両版 `Resources/Raw/player-catalog-manifest.json` | `84bccd7e0b0162cc48c8f842888abfd6509f7d38` | 91 |
| main `tools/validate_player_catalog.py` | `7edfaa390858b235df2b0c7dd96e1680592afdb8` | 8,486 |
| Local08 `tools/validate_player_catalog.py` | `46d1ec5c97402800644f2c5adde2eb3abc765998` | 9,498 |
| 両版 `tools/normalize_player_history.py` | `abf9d2fce28f2dd386fd29f66ac3827cefee2eb5` | 6,887 |
| main `SeasonCatalog.cs` | `2440f5b07f660bc783313c1b9cb29c366d3d9f53` | 9,887 |
| Local08 `Core/OneRugbyNavi2.Core/SeasonCatalog.cs` | `9a3ec69bb5f90d59891e43a6ea142839904aab20` | 9,934 |

両catalogは1,446選手でplayerId集合が同一。catalogRevisionだけでなく、6選手の`sources`配列だけが変わり、`representativeHistory`を含む他のprofile/history fieldは同じだった。Local08版はmain版よりsource recordが7件多い。追加recordのfield claimがvalidator出力を変えた。

| main時点でfield claimなし → Local08で追加 | 内部playerId | Local08 source claimの発行者・確認日 | claim件数 |
|---|---|---|---:|
| アキ・トゥイバイララ | `leagueone-124-13737` | New Zealand Rugby / 2026-12-01 | 1 |
| ジェームス ロウ | `leagueone-125-james.html` | Irish Rugby / 2026-12-01 | 2 |
| ジョージ・ブリッジ | `leagueone-127-george_bridge` | New Zealand Rugby / 2026-12-01 | 1 |
| マラカイ エナシオ | `leagueone-128-malakye_enasio` | World Rugby / 2026-12-01 | 1 |
| ジャック・ボーウェン | `rugbydb-132-26533` | NSW Waratahs / 2026-12-01 | 1 |
| ドミニク・ロペティ | `leagueone-127-dominic-ropeti` | New Zealand Rugby / 2026-12-01 | 1 |

main版で不足と報告された8 IDsは次のとおり。`representativeHistory`以外の追加validator error/warningは4組の実行で発生しなかった。

| 内部playerId | main | Local08 |
|---|---:|---:|
| `leagueone-124-13737` | 不足 | claim追加 |
| `leagueone-124-13738` (Hunter Paisami) | 不足 | **不足** |
| `leagueone-125-james.html` | 不足 | claim追加 |
| `leagueone-127-grant_williams` (Grant Williams) | 不足 | **不足** |
| `leagueone-127-george_bridge` | 不足 | claim追加 |
| `leagueone-128-malakye_enasio` | 不足 | claim追加 |
| `rugbydb-132-26533` | 不足 | claim追加 |
| `leagueone-127-dominic-ropeti` | 不足 | claim追加 |

両validator × 両dataのmatrix:

| validator / data | errors | review warnings | 診断 |
|---|---:|---:|---|
| main validator × main catalog | 8 | 0 | 上表の8 IDs |
| main validator × Local08 catalog | 2 | 0 | Hunter Paisami、Grant Williams |
| Local08 validator × main catalog | 8 | 0 | 上表の8 IDs |
| Local08 validator × Local08 catalog | 2 | 0 | Hunter Paisami、Grant Williams |

main validatorはmain ROOTの`SeasonCatalog.cs`、Local08 validatorはCoreへ移動した`SeasonCatalog.cs`を読む。比較したvalidatorの差はcatalog引数/root-object check、registrationCategories型検査、`SeasonCatalog`読み込みpathなど。`representativeHistory`非空値に対してsource.fieldsが当該fieldを含むかを見る規則とnormalizerは同じであり、交差matrixでも同じdataに対する診断集合・数が一致した。`SeasonCatalog`から抽出される現在27チームのID/name/division集合も一致した。従って今回確認できた8→2は**validator緩和ではなく、Local08 dataで6選手に7件の出典claim metadataが追加された差**で説明できる。

ただしvalidatorが確認するのは`sources[].fields`に`representativeHistory`が書かれたことまでで、各URLの内容が登録historyの事実を裏付けるかは検証しない。Local08でなお不足する2件のsource claimも解決扱いにしない。上記7件のsource URLはLocal08 catalog内に記録されている。今回webで原ページを再確認しておらず、source claim追加だけを事実確認や公開承認と同一視しない。catalog revision差はmain `2026-11-22`、Local08 `2026-12-01`。

## revision 11候補・現行appの未確認表示

候補は`player-data-review/2026-12-02` @ `55949e0b6ac47d35fecfc2286908eed0f1d4d57c`、revision 11。manifest SHA-256 `3921D57E6BF2936278E983BD9A976C7E7253B4DE8D249809B11A39B1D1F2EC87`。27 teams / 27 shards / 1,451 records。Local08で全shard byte length/SHA照合、Python v2 validator (source gap 0 / legacy conflict 0) と候補C# integration test (1 passed) の証拠があり、Local09ではその固定candidateに変更がないことを維持した。過去の全byte照合を理由なく繰り返していない。

候補report `docs/player-data-review-2026-12-02-final-verification.md` は1,381件のseason category rowと未確認70件を記録する。内訳はA-1 1,048、A-2 156、B 124、C 53、未確認70。未確認が多いteam IDは137 (13件)、148 (11件)、129 (9件)。これは追加調査の優先順位案であり、選手の所属・退団・資格の推測ではない。公式名簿に見当たらない選手には登録審査中等の可能性があるため、現reportどおり未確認のまま扱う。70件の全内部ID/チーム別一覧は候補reportにあるため、ここへ重複転記しない。

現在のapp契約では対象seasonのrowがない選手は`カテゴリ未確認`となり、前seasonのcategoryを繰り越さない。`PlayerRegistrationCategoryLogicTests`にmissing/旧season非継承/filterの既存確認がある。今回候補のカテゴリを補完・変更せず、個別選手の公式事実確認もしない。validatorのpassは個人の正確性・出典の妥当性を保証しない。

候補の資料にsource publisher、URL、checked date、field scopeが記録されていることは確認できるが、当該情報の正確性に加えて選手情報・代表歴・チームロゴ画像/商標の再配布権、必要な帰属表示やNOTICEが確認済みとは言えない。`LICENSES.txt`はソフトウェア依存関係のlicense textを記録し、チームlogo assetの利用許諾を証明しない。権利者/データownerの判断待ち。

## 配信・署名・統合ゲート

- 現行appのv2 manifest URIは`https://raw.githubusercontent.com/tksapec/OneRugbyNavi2/player-data/player-data/manifest.json`。2026-12-05のread-only確認でremote `player-data` branchなし、HTTP HEAD 404。review branchはdelivery branchではない。
- 承認済みcandidateを公開する場合、ownerが正式`player-data` branchとimmutable manifest/shard layoutを承認してから、revisionを単調増加させる。同一revisionのbytesを変更せず、誤名/未参照shardを配信しない。
- 公開前: 固定manifest/shard全byte size/hash、schema/count/category/source-gap/conflict、個別事実と再配布権の承認を確認。公開処理は既存branch HEADを親にする通常commit/compare-and-swap更新だけを使用し、force更新をしない。
- 公開後: raw HTTPS manifestと全shardをGETしbyte size/hashを照合、app integrationで更新/cache fallback、低速/404時の旧valid cache維持を確認する。rollbackは古いrevisionへmanifestを戻さず、修正bytesを新revisionとして出す。公開branch作成や実通信更新は本Local09で行っていない。
- main統合前にLocal08→Local09差分、関連未統合source/data変更、保護branch policy、全testと最終端末結果をreview/owner承認する。未レビューのmain統合、PR、release、外部公開はしていない。
- 現行artifactはversion 1.0.0/code10000のdebug署名APKであり正式配布物ではない。formal signing certificate/private key、release version、旧install migration方針は未指定。署名不一致を既存app削除で回避しない。keyを探索・生成・取得していない。
- `LICENSES.txt`の依存package記録は維持する。正式配布前にpackage noticesと画像/チームlogo/data sourceごとの使用条件をownerが確認する必要がある。

## 判定と残件分類

| 優先 | 内容 | 判定 |
|---|---|---|
| Release blocking | `player-data`配信branch/URLがない。 | ownerが正式branch/pathと公開承認を出すまでv2 data updateは公開不可。 |
| Release blocking | main v1 catalogでは8件のfield claim不足、Local08 candidate app dataでは2件不足。 | mainに配るv1 catalogのsource補完またはownerによる文書化した例外が必要。Hunter Paisami/Grant Williamsの出典事実を確認する。 |
| Owner approval | revision11の各profile/category/sourceの実事実、未確認70件の扱い、source/asset rightsと帰属。 | data owner/権利者の確認を待つ。absenceをfalse factへ変換しない。 |
| Owner approval | main統合、formal signer/version/release workflow、app data migrationの方針。 | 本branchでは変更・実施していない。 |
| Low UX residual | 別tabから戻った保持中のSchedule detailが、他画面で解除した予定の古いaction labelを一度表示。 | More/Homeは空で、fixtureを再度開くと「追加」に復帰。予定更新のfixture/`updatedAt`条件付き解除はstale snapshotを拒否する。release受入前に保持tab再活性化時の表示更新を決める。 |
| Constrained residual | API24、TalkBack/font scaling、特殊cache corruption/WAL/電源断等。 | [Local09受入表](local-09-acceptance.md)に証拠と必要度を分類し、通常端末で無理に故障注入しない。 |

以上により、ロゴの画面修正が完了しても、選手データの公開や正式releaseの承認には到達していない。次のrelease candidateではdata ownerがsource/rightsと不足2件・未確認70件を判断し、正式配信先・main統合・署名計画を一度に指定する必要がある。

## Local 09 修正・検証結果 (2026-12-05)

- 保存予定から生成する`Match`にseason別logo path/badgeが引き継がれない原因を修正した。Home予定カード、保存予定一覧からの詳細、Schedule cache一致からの詳細に同じ`TeamLogoResolver`を渡す。fixture identity/保存照合は変更していない。
- mapperの6 focused testsはRED (未実装型のCS0103) / GREEN 6 passed。C#全tests 519 passed、0 failed、0 skipped。revision 11 candidate manifestをprocess-localで指定。Python suite 29 passed。analyzer verifyに差分報告なし (workspace読込warning 1件)。4プロジェクトdirect/transitive advisory照会は該当0。
- Debug clean/buildは0 warning / 0 error、Release publish成功。成果物SHA-256 `12F5CF25A4347FD1FA6E0058B0B3A49BFC1BB3E361BA60D0D63BFEBF67345643`、31,940,900 bytes。package/version/min/target API/arm64-v8a+x86_64/signatureを確認。`LICENSES.txt`は26,425 bytes / `146EDA24ABF115F7839547C6F23737CB8E4E5421C2593E42BD713EE29BF8467C`。正式artifactではなくdebug署名。
- Motorola Edge 40 / Android15 / API35 user 0へ通常upgrade install成功。合成D2 fixtureでHome予定カード、More予定一覧・詳細、Schedule詳細、seat/noteの保存/再表示を確認。Home、Schedule、More、Teamsの画面とback/tab遷移を確認し、予定解除後に予定一覧が空、既存Home favorite fixture/logoが残ることを確認した。Teams初期表示の6/27 logosを目視確認。詳細と限界は[Local09受入表](local-09-acceptance.md)。
- `.NET`証明書storeと既存debug keystoreはbuild前後でfingerprint/hash不変。署名鍵の生成・探索なし。`DOTNET_GENERATE_ASPNET_CERTIFICATE=false`をprocess-local指定。
- v1 catalog/validator 4-way差異の結論は既述のとおり。候補manifest SHAは`3921D57E6BF2936278E983BD9A976C7E7253B4DE8D249809B11A39B1D1F2EC87`のまま。Local08での27shards照合記録を再利用し、今回のC# full suite内candidate integrationを実行。70未確認category、2件の不足field claims、原sourceの実内容・data/logo rightsは未解決。
- 差異監査のGit archive展開は`C:\Users\e1399\AppData\Local\Temp\OneRugbyNavi2-Local09-v1matrix-0c168fdfe06d4e208cf2334fdcac296f`に残存。Local08実行時に削除が実行policyで拒否されており、本工程もpolicyを回避した削除は行わない。

したがって、Local09の修正・指定範囲の端末確認を終えても、**正式release判定は引き続き不可**。上表のowner approval、公開branch、data/source accuracy and rights、正式署名、main統合、未実施の特殊条件受入が残る。

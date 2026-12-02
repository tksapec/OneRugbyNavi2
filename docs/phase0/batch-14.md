# 統合Batch 14 実施記録

- 指示: `codex-instructions:docs/codex/batch-14.md` SHA `4faf9165d0f345ca3550962b37c3fb5064ff565c`（確認済み、参照専用、mergeなし）。
- 開始状態: `codex-work/batch-13` / `847836fbb95558f4dc30fc3a15e37bcc78506075`、clean。作業ブランチ`codex-work/batch-14`。
- main `ef71554180084bbbecc5575c14581e7a434b8f1c`、player-data review branch `55949e0b6ac47d35fecfc2286908eed0f1d4d57c`は変更していない。revision 11候補はPython/C#検証入力のみに使用。
- 製品機能・DBスキーマ・player dataは変更なし。新しい性能最適化を加えず、高影響異常系の再現/保存確認を優先した。

## 変更

- `PlayerCatalogDistributionService`の内部test constructorに削除I/O delegateを注入できるようにした。公開constructorの削除処理は従来どおり`File.Delete`。budget本体は変更なし。
- `Failed_shard_cache_eviction_preserves_active_generation_and_retry`: >32MiB unreferenced実ファイルへの削除失敗→revision7 envelope保持→削除可能後のretryで容量解放とrevision8原子的切替を検証。
- `Invalid_replacement_seed_preserves_user_data_and_allows_safe_retry`: 隔離rootでprobe dataを含む既存SQLiteにinvalid seedを供給し、`SqliteException`、DB hash不変、valid seed retry後もprobe row/hash維持を確認。
- `Typed_catalog_validation_matches_json_parse_and_roundtrip_contract`: typed `TryValidate`、JSON parse/roundtripのvalid acceptanceと`registrationCategories:null`拒否を比較。
- 詳細な異常系証拠表は[`coverage-batch-14.md`](coverage-batch-14.md)。性能測定は[`performance-batch-14.md`](performance-batch-14.md)。APKおよびlicenseは[`apk-artifact-license-batch-14.md`](apk-artifact-license-batch-14.md)。

## 検証

- 新規異常系4テスト: 4 passed。seed preservation testを具体例外型`SqliteException`に固定して追加実行し、passed。
- C# full coverage run (candidate manifest指定): 413 passed / 0 failed / 0 skipped。
- Coverage: Core 93.0/78.1% line/branch、Infrastructure 78.5/61.5%、合算84.3/69.5%。Batch13比ではInfrastructure +0.1/+0.1 percentage point、合算は同じ。Infra branch 70%目安は未達。coverage値だけで品質改善とは見なさず、分岐別の証拠はcoverage記録に記載。
- Python full suite 26 passed + 7 subtests passed。revision11 Python validatorとC# production distribution validatorが成功（2026-27、revision11、1,451 players、27 teams/shards）。
- Android Debug/Release build成功、各0 warning/0 error。NuGet vulnerability scan direct/transitiveはApp/Core/Infrastructure/testの各projectで該当なし。`dotnet format analyzers ... --verify-no-changes`成功。
- Release APKは32,588,202 bytes、SHA-256 `ae4e519b2b930cad8da94be60da995988864414f60d90a17254a9b94e08178cd`（Batch13とbinary一致）。ID/API/ABI/permissions/signature/NOTICEを再確認。開発用Debug署名。
- `git diff --check`およびgit/remote確認結果は最終報告に記録する。

## 性能とSBOM

- 同じ固定入力・SDK・Release harnessでBatch14直前/再測定を取得した。one-shard割当は283,666,763→297,950,962 bytes (+5.0%)、initial 150,375,866→147,831,011 (-1.7%)、all-shardとoversizedはほぼ同値、legacy migrationは+0.8%。時間差はCPU負荷を固定できないので改善/悪化の因果に結びつけない。30%削減目標未達。性能ロジックは変更していない。
- APK全体hash/sizeはBatch13同一、NOTICEも一致するため、既存34対象SBOMを再利用。残り6 native runtime binariesのSDK/intermediate同一hashは今回も未発見。DEX class、assembly-store internal assemblyの一対一帰属も未確定。完全SBOMとは言わない。

## 残件とCloud完了境界

- Cloud重要: 今回の高影響ケースは個別に証明した。残りの`LeagueOneDatabase`置換rename/backup rollback失敗、OS permission deny、SQLite任意破損値、TeamCatalogParserの不正source URI/redirect、公式HTMLの将来変更は専用fixture/制御可能なfilesystemまたは外部定義が必要。production bugは確認していない。
- 低優先: branch coverage目安と性能30%目標は未達。達成のためにデータ契約や同期方式を変更する根拠はない。native runtime/DEX/assembly詳細帰属を進めるならSDKの非公開生成元・official mapping metadataが必要。
- 環境制約: `dotnet-trace`、Android Emulator/Appium、`/dev/kvm`、ADB接続deviceなし。peak memory/GC/端末UI/OS権限差は未計測。
- 実機/ローカル必須: API24端末と代表端末で画面サイズ/font scale/TalkBack、同期/offline/background/resume、backup/restore、旧版DB移行、起動/frame/memory受入。local Codexへは移行していない。
- ユーザー/権利: release鍵、署名証明書、ストア配布、画像/ロゴ権利はユーザー/権利者確認待ち。公開/Releaseは行っていない。
- ChatGPT選手データ: revision11 candidateの機械検証は成功。事実確認、正式player-data branch反映/公開は行っていない。

Cloud上で実施可能な重要な再現・データ保全・ビルド/validator/scanは実施した。実機受入やユーザー/権利者承認が残るため、Cloud完了はリリース許可を意味しない。全Cloud blockerが解消したかの最終判断はChatGPT/ユーザーに委ねる。

## モデル・利用

実行環境からメインモデル名、推論強度、トークン利用量を確認できなかった。ユーザー指定のGPT-6 Luna/軽が選ばれたとは断定しない。上位モデル・サブエージェントは使用していない。

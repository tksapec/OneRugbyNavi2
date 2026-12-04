# Batch 19 修正指示 改訂2 — Batch 18最終監査を取り込む

2026-12-05
製品・テスト基準: codex-work/batch-17 / 6daf044a439bb0de7ba98b09372bed34c3d02e0d
開始: codex-work/batch-18 / f7e2011a3b569e03305af5e87cafb229040bc3f2
作業・保存: codex-work/batch-19
元指示書: codex-instructions / e0e4549ac333edddea74b118ab99215f894cc451 / docs/codex/batch-19.md
main基準: ef71554180084bbbecc5575c14581e7a434b8f1c
候補選手データ（読取専用）: player-data-review/2026-12-02 / 55949e0b6ac47d35fecfc2286908eed0f1d4d57c

## 0. 適用方法・前提
元指示書を固定SHAから取得し、本改訂と併せて実施する。相違点は本改訂が優先。元指示書のC01〜C10の原因調査、RED/GREEN、限定修正、最終検証、Git制約をすべて維持する。開始SHAは上記のBatch18最終SHAへ変更。ChatGPTは固定対象368 tracked blobと最終台帳368行のpath・blob SHA一致、状態完了368、途中/未確認0、重複0、Batch17からBatch18の差分が新規監査資料4件のみであることを確認した。画像等は機械/形式検証を含む。全体監査資料は完了承認済みだが、全suite/validator/analyzer/NuGet/実機の今回再実行はない。Batch18の全体監査を再開・反復しない。実機受入・正式配布の承認ではない。
元指示書の「Batch18未完了」記述は途中時点の履歴であり、最終状態は本改訂とdocs/phase0/batch-18.md末尾に従う。最終監査4文書を保存し、変更しない。
原則としてGPT-6 Luna、推論強度「低」（UI上の「軽」/Low）を使用し、Superpowersを実使用する。元指示書のGPT-6.1 Terra・軽の指定は本改訂で上書きする。今後の作業もGPT-6 Luna・低を原則とし、ユーザーが明示的に別モデル・推論強度を指定した場合のみ、その指定を優先する。無断でモデルや推論強度を変更しない。独立レビュアーも設定可能な範囲で同じ方針に従い、設定確認不能ならその旨を記録する。元指示書のusing-superpowers、receiving-code-review、systematic-debugging、writing-plans、test-driven-development、executing-plans、requesting-code-review、verification-before-completion等の手順と制約を継承する。モデル/推論強度の確認不能を明記。範囲外の全面監査をせず、対象指摘の修正に集中する。
ChatGPTの確認時点ではcodex-work/batch-19は存在しなかった。既に別セッションで作業開始済みの場合は既存変更を破棄せず、固定Batch17製品基準・既存HEAD・差分を確認し、Batch18最終監査資料との整合を報告する。元指示書開始SHAから既に進行している場合の履歴書換え・force push・無断mergeは禁止。必要なら新規承認を得るまで開始SHAの変更操作を保留し、既存変更を保護する。新規開始ならBatch18最終SHAから通常branch作成。

## 1. 指摘IDの対応（必須）
元指示書C01〜C10はそのまま維持する。Batch18最終監査のC01〜C05は同内容。Batch18のC06〜C12は元指示書のC06〜C10とは異なる内容なので以下の追加IDを使用し、実施記録・テスト・コミット・レビューで取り違えない。表の旧IDはBatch18監査資料内だけのIDであり、元指示書のIDを上書きしない。
- C11 = Batch18 C06: iOS Privacy Manifest UserDefaults宣言（将来iOS対応時の残件、P3）
- C12 = Batch18 C07: テスト用AppData/TEMP残留（P3）
- C13 = Batch18 C08: 性能計測の異常終了時一時DB残留（P3）
- C14 = Batch18 C09: v2 validator不正JSON root例外（P3、合成再現記録あり）
- C15 = Batch18 C10: v1 validator不正nested row例外（P3、合成再現記録あり）
- C16 = Batch18 C11: 同revision移行で欠損shardを正常扱い（P2、CLI再現記録あり）
- C17 = Batch18 C12: 過去性能artifactのSQLite migration byte不整合（P2、資料問題）

## 2. 追加タスク
優先順: 元指示書Task A/B（C01/C07/C06/C09）、C16（配信生成品質）、残り元指示書Task C〜G、C14/C15、C12/C13、C17資料/検証。C11は保留判定の記録のみ。互いに関係する変更は一緒に確認し、個々のRED/GREENは独立させる。既存テストや過去の資料を無断削除しない。

### C11（Batch18 C06）将来iOS対応
OneRugbyNavi2.csproj L4のtargetはnet11.0-androidのみ。Platforms/iOS/Resources/PrivacyInfo.xcprivacyのUserDefaults宣言とPreferences利用を確認するが、今回iOSのターゲット復活、理由コード追加、ビルド、法的適合判断は行わない。将来iOS配布時に実API・公式理由コード・バンドル内容を確認する残件として記録。

### C12（Batch18 C07）テスト環境の一時root
対象 tests/OneRugbyNavi2.Core.Tests/ScheduleCacheStoreTests.cs、TeamCatalogFetcherConcurrencyTests.cs、FileSystem.AppDataDirectoryテストstub/fixtureの定義・全利用者。共有TEMP rootがテストプロセス終了後に残る候補。
- RED: 隔離TEMPで対象suiteの前後のrootを比較し、実際に作成したDB/cacheが残ることを確認。所有root・静的Configure・並列テスト・SQLite pooling/接続/sidecarを調査。
- GREEN: rootを所有するtest fixture/assembly teardown等で、利用者がすべて終了した後に自分が生成したrootのみを確実に整理する。途中テスト失敗時も可能な限り整理。共有rootを個別テストの途中で消さない。他プロセスのroot、既存TEMP、実AppDataへのワイルドカード削除は禁止。SQLiteハンドル/プールの終了、再実行・並列実行・他クラスのデータ保全を確認。強制kill等の後片付け不能は限界として記録。

### C13（Batch18 C08）性能計測一時DB残留
対象 tools/performance/Program.cs L54–61,88–91,143–159と関連helpers。例外時に通常経路のDirectory.Deleteへ到達しない静的根拠。
- RED: 所有する隔離root生成後の意図的例外で残留を検証。製品DBは使わない。
- GREEN: 計測用rootの所有/寿命をtry/finally等で管理し、接続/プールの解放後に自身の生成物だけを整理。元例外をcleanup例外で隠さない。正常終了の結果JSON/CSVを維持。強制終了時の保証はしない。全性能ハーネスを繰返す必要はなく、限定的な正常/失敗fixtureで確認する。

### C14（Batch18 C09）v2 validatorのmalformed shape
対象 tools/player_data_v2.py L343–357、tools/validate_player_data_v2.py、既存Pythonテスト。JSON parse後rootがobjectでない場合にdocument.getでAttributeError。ChatGPTが該当コードを照合済み。Batch18ではdescriptorのsize/SHA/pathを整合させた配列rootで例外を再現。
- RED: 合成releaseのshard rootがarray/null/scalarのケース、実CLI入口で非zero、INVALID診断（対象path付き）、tracebackなしを期待。manifest/root/descriptorの既存正常検証を維持。
- GREEN: root/関連shapeを境界で明示検査し、validation errorを返す。広いException捕捉で未知のプログラム欠陥を隠さない。hash/size/path/schema/season/team/player count/出典/カテゴリ等の既存条件を弱めない。必要に応じ同じ入力経路にある明白な型検証漏れを同一範囲で扱う。正式データ変更禁止。

### C15（Batch18 C10）v1 validatorのmalformed nested row
対象 tools/validate_player_catalog.py L122–126、validate()/main()、関連Pythonテスト。registrationCategoriesのnull/scalar要素にcategory.getを呼ぶ。Batch18ではnull行でAttributeErrorを再現。ChatGPTもコードを確認。
- RED: registrationCategoriesのmalformed collectionおよびnull/scalar rowを隔離入力で再現し、該当選手/field/rowのエラー、nonzero、tracebackなしを期待。CLIが固定pathを使う場合は既存実データを上書きせず一時worktree等を利用する。
- GREEN: list/object/必要な値型を検証しエラー収集へ統合。正常な空配列・既存許容null等の契約を調べ、欠損必須値を正当化しない。他の同一経路の明白な型異常も限定検証。正常catalogの検証結果・既存警告・終了コードを維持。データ事実修正はしない。

### C16（Batch18 C11）同revision移行で欠損shard成功扱い（優先）
対象 tools/migrate_player_catalog_v2.py L32–44、build_release/validate_release/CLI validator、既存migrationテスト。生成manifestと既存manifestが同revisionで同一内容の場合、実ファイルの存在/内容を検証せずreturn 0。Batch18のCLI試験では初回移行→先頭shard削除→同revision再実行でexit0かつ欠損維持。ChatGPTもコードを照合。
- RED: 完全な同revision no-op、欠損shard、同サイズ改変shard、サイズ不一致、孤立した非参照ファイル、revision退行・同revision異manifestを一時出力で試験。欠損/破損は非zeroかつ具体的診断、manifest/既存shardを変更しないことを期待。正常no-opはexit0、変更なし。
- GREEN: 同revision no-opに入る前にmanifest参照先すべての実ファイルの存在・byteLength・SHA-256（またはbuild_releaseの生成済みbytesとの完全一致）を安全なpath境界で確認する。今回は欠損/破損の明示拒否を採用し、自動復元・上書きは行わない。孤立ファイルは勝手に削除しない。既存immutable shard・manifest revision単調増加・同revision異内容拒否を維持する。可能なら現行validatorを再利用する。公式配信先/製品データ/候補branchは触らない。データの生成ツールを修正するだけで正式配信を行わない。

### C17（Batch18 C12）性能資料のbyte不整合
対象 docs/phase0/performance-batch-11/12/13/14の7 JSON/対応CSV、tools/performance/Program.cs。報告では100行migrationのExtraBytes 177160 vs detail 173040、1000行4707312 vs detail 0。ChatGPTもBatch14 JSONで当該値を直接照合。過去測定時のハーネス版/転記・生成経路が未確定で正値不明。製品障害ではない。
- 7 JSON/CSVの該当フィールドを照合し、根拠を新規Batch19文書に追記する。履歴数値を推測で置換しない。SQLite file-growth容量の過去比較根拠には使えないことを明記。時間・割当値も今回再測定していない限り既往証拠として扱う。
- 現行ハーネスで値が同じ差分式に由来するか、JSON/CSV exportの生成経路・集計単位・DB/WAL/SHM扱いを確認。測定コードに実際の不一致原因が見つかれば限定修正。今後の測定でsource SHA/生成物識別、直前/直後の同条件DB+sidecarサイズ、summary/detail/CSV一致を検証できるよう最小のガードまたはテストを追加する。過去の正値を推定しない。限定fixtureまたは既存artifactによる整合性検証を優先し、全性能ベンチマーク再実行や性能改善は要求しない。C13との関係を考慮する。

## 3. 最終検証・記録
元指示書の最終検証をすべて維持。追加ツール/テストのRED/GREENと回帰を含めて最終C# suite（基準431件/skip0）、Python suite（基準26件）、revision11 Python/C# validator、analyzer、NuGet、clean Debug/Release publishとAPK由来・hash/署名/NOTICEを確認。修正後の最終コードと検証SHAの一致を示す。全suiteを必要以上に反復しない。新規データを正式反映しない。
docs/phase0/batch-19.md等にC01〜C17を重複なく記録し、元IDと追加IDの対応表を載せる。C11の保留、C17の過去数値未確定を成功/修正済みと扱わない。過去のBatch18の指摘・テスト証拠を今回の再実行に混同しない。実機・正式署名・配布権利等は残件。独立reviewerは今回差分に限定し、C01/C07、C06/C09、C16、追加ツール修正・データ保全/テスト品質を重点確認。
元指示書のGit/権限/停止条件を維持。codex-work/batch-19に通常commit/push、main/Batch17/Batch18/指示書/選手データbranch不変、Actions/PR/merge/release禁止。日本語で17件の判定、根拠・RED/GREEN、実施した検証、Superpowers/モデル、最終SHA、未確認事項を報告して停止。ローカル移行は承認まで保留。

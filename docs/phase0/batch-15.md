# 統合Batch 15 実施記録

- 指示書: `codex-instructions:docs/codex/batch-15.md`、blob SHA `8af82d84a6c3543fbcd343b132cc742e5d1f9ad8`（指定確認済みSHA `6c70e0f2689d4d8f74644331c599015bd997e741`）。指示書branchは参照のみ。
- 開始: `codex-work/batch-14` / `060e0cdb20aae84ccadf10969765ed20e71d6409`。作業branch: `codex-work/batch-15`。
- 変更範囲をDB置換時の保全と残存重要異常系に限定。性能・coverage数値目標を追うための追加作業はしていない。UI、選手事実、SQLite schema、依存関係は変更なし。

## DB用途と修正

`LeagueOneDatabase`が管理する`leagueone.db`は、同梱seedから作る公式日程参照用DB。日程キャッシュSQLiteおよび観戦予定（seat/note等）を保持するユーザーDBとは別ファイルであり、今回の置換処理は後二者に触れない。

- seedのversionを読み、置換対象seedには`PRAGMA quick_check(1)`と期待するversion情報を検査してから採用する。
- 置換前backupはtimestamp+GUIDで一意な名前を使い、仮ファイルへコピーし、長さとSHA-256を照合してから確定する。backup作成中の失敗では元DBを消さない。
- DBを先に削除せず、同一AppDataRoot内のrename-style overwriteで置き換える。既存DBのSQLite connection poolを置換前にclearする。
- 置換が失敗してDBがない/利用不能な場合は検証済みbackupから復元する。復元も失敗すればbackupを保持したまま明示例外にする。次の初期化では有効なbackupを検査して復旧を試みる。
- 初回seed不正、backup copy途中失敗、置換後の復元失敗と新instanceでの再起動復旧、version更新、複数世代backupを実ファイルSQLite fixtureで検証する。DB hash/probe rowと観戦予定cache markerを確認し、旧データが保持されることを確認。

## 追加の異常系

- `ScheduleSqliteRepository`: 不正なsnapshot item_countを部分/破損状態として認識し、以前の成功payload/時刻および観戦予定seat/noteを保持。通常fetchのretryでsnapshotを更新できることを確認。製品実装修正は不要だった。
- Team catalog: 外部hostおよびHTTPSからHTTPへのredirectは拒否し、前回の有効cacheを返しcache bytesを変更しない。正当な相対同一origin redirectは許可。悪意あるlogo hrefを含むpartial入力は永続化せず、画像URL allowlistも拒否する。不正source URIはindex parseを失敗扱いにする。
- `TeamCatalogParser`は製品コードからの呼出箇所がないため未改修。未使用parserの安全性を実運用経路の保証として扱わない。

## 検証結果と制約

- 変更前のBatch15実行記録: C# full coverage run 422 passed / 0 failed / 0 skipped。Core 93.0/78.1%、Infrastructure 79.2/61.9%、合算84.6/69.7% line/branch。revision11候補manifestを指定。
- Python 26 tests + 7 subtests passed。revision11 Python validatorとC#配信validator成功（2026-27、revision11、1,451 players、27 teams/shards）。候補は一時パスでのみ使い、製品へコピーしていない。
- Android Debug/Release buildは各成功、warning/error 0。NuGet脆弱性確認は全対象に該当なし。`dotnet format analyzers --verify-no-changes`成功。
- Batch15の最終変更後、現在の再開環境には`dotnet`が存在せず、更新したassertionを含む対象テストの再実行はできなかった（`dotnet: command not found`）。よって上記full runはその最終assertion追加前の証拠である。今回の追加テストはbatch記録にあるfixture上の実行結果を含むが、再開時に再検証できていない。
- Cloud性能の固定入力15標本: 約248 KiB DB seed version置換で中央値1.769ms→2.901ms、+1.132ms（~64%）。baseline p95 2.743ms、変更後p95 15.573ms（単発外れ値）。希少な小ファイル更新の処理であり、Cloudの絶対時間・変動を性能一般へ外挿しない。性能目標追跡や最適化は行っていない。
- Release publish APKはBatch14と同一SHA-256 `ae4e519b2b930cad8da94be60da995988864414f60d90a17254a9b94e08178cd` / 32,588,202 bytesの記録。APKに含まれるコード差分の反映有無をこの再開環境では再確認できなかったため、新しいAPK検証を実施済みとはしない。Batch14 artifact/license reportのみ参照。

## Cloud終了境界

Cloud内の隔離DB/SQLite/HTTP fixtureで再現可能な高優先異常系は修正またはデータ保全を確認した。別DBのユーザー予定を置換処理が操作しない設計も確認した。現時点でCloudで再現した未修正の重大データ損失問題はない。

一方、電源断/OS killの厳密な瞬間、Android filesystemのrename/SQLite/WAL挙動、active SQLite reader、API24実機、upgrade/backup/restoreはこの環境では確証できない。Cloud作業はコード/fixture中心の範囲で完了候補だが、実機受入・Release承認を意味しない。最終判定はユーザー/ChatGPTに委ねる。

残件の詳細と受入条件は[`cloud-completion-assessment.md`](cloud-completion-assessment.md)、実機手順は[`local-codex-handover.md`](local-codex-handover.md)。

## モデル

実行環境から実際のメインモデル/推論強度および利用量を確認できなかった。GPT-6 Luna/軽の使用を断定しない。サブエージェントは使っていない。

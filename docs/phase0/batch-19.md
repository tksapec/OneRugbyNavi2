# Batch 19 修正・検証記録

基準: `codex-work/batch-18` / `f7e2011a3b569e03305af5e87cafb229040bc3f2`
保存先: `codex-work/batch-19`
指示書: `codex-instructions` / `47e23bb2c7c1c7d5e89094596cc97d93dad6d4fc`
製品データ候補: `player-data-review/2026-12-02` / `55949e0b6ac47d35fecfc2286908eed0f1d4d57c`（読取専用）

改訂指示書を優先し、Batch 18の最終監査資料は変更していない。C01〜C10は元指示書のIDを維持。追加IDはBatch 18 C06〜C12をC11〜C17に対応させた。公式選手データは変更していない。

## 指摘ごとの結果

| ID | 判定 | 根拠・変更・検証 |
|---|---|---|
| C01 | 修正 | `match_key`は内部保存キーとしてのみ使われることを再確認。重複行は衝突suffixで区別し、fallbackキーは長さ付き各フィールドで連結する。MatchId/MatchCode/元payloadは変更しない。年次HTML→parser→merge→SQLiteの3重複行、同IDで異なる得点、完全重複、fallback delimiter衝突を保持。別カテゴリの保存も確認。実SQL triggerでINSERT障害を注入し、全カテゴリtransaction rollbackと観戦予定seat/note保全を確認。 |
| C02 | 条件付き修正 | Batch18の合計3世代サイズだけでは失敗しない評価を維持。current/previous保護shardと新shardだけで容量を超える場合、検証済みgenerationはmemoryで処理し、新shardの永続化を省く。異なる3世代を用い、テスト専用の小容量境界でrevision 9有効化とcache非保存を確認。実上限32 MiBでの実データ障害は未確認。 |
| C03 | 修正 | backupのファイル名に含むUTC作成時刻を主順序、名前をtie-breakに使用。旧命名でtimestampを読めないbackupはmtimeにfallback。2つの有効backupのmtimeを逆転させ、意図した新しい世代を復元するテストを追加。電源断/WALは実機未確認。 |
| C04 | 修正 | 初期cache読込前にgenerationを取得し、cache await後とrefresh開始前に世代一致を確認。後発の手動更新・season更新に初期cacheを上書きさせない。MAUI画面遷移を制御する独立UI harnessはなく、Cloud Debug buildでコンパイルを確認。 |
| C05 | 修正 | 選手ページのvisibilityを記録。初回ロード終了後、非表示ページから自動catalog更新と検索計算を開始しない。共有load/update自体は不要にcancelしない。復帰時に検索結果を再計算する。端末navigation/画面再表示の実機確認は未実施。 |
| C06 | 修正 | manifestの非数値整数、非object row、category codeの型違い、必須category definitions欠損、重複season definitionsを`InvalidDataException`系の不正入力として正規化。hash/size整合済みcurrent-envelope異常の5形状からprevious generationへfallbackし、revision更新retry成功をテスト。広いcatchは追加していない。 |
| C07 | 修正 | 同じattendance identityのschedule候補が複数ある場合、試合詳細から追加・解除を無効化し理由を表示。保存済み予定ページからの明示編集/解除と保存済み予定を起点にした詳細操作は維持。Repositoryは同じ provisional keyを異なる対戦に再利用して既存seat/note等を上書きすることを拒否。matcherおよび隔離SQLiteテストを追加。実UI操作は端末未確認。 |
| C08 | 修正 | キャッシュ画像のsignature/boundsに加えて、ファイル名SHA-256と実byte hashの一致を検査。破損/別画像bytesはcache hit・fallbackとして返さず、検証済みbytesをtemp fileから置換し、置換後検証を通ってからmetadataを書き込む。valid bounded PNG header、破損、同じ寸法で異なるcontent hash、size上限をCore testで確認。HTTP/decoder実描画は未確認。 |
| C09 | 修正 | envelopeのatomic replacementをcommit pointとし、marker/cache cleanupを回復可能な後処理に分離。commit後のcleanup I/O failureで更新を失敗返却しない。cleanupは短い独立3秒期限で行い、取消は後処理範囲で扱う。隔離cacheにcleanup I/O failureを注入し、revision 8が返り、再読込でもrevision 8、孤立ファイルが残ることを確認。 |
| C10 | 修正 | snapshotsとfixturesの両DELETEをSQLite transaction化。legacy JSONはMigrationGate内で先に削除し、その削除が失敗したらSQLite削除へ進まない。fixture DELETE trigger障害で両table rollbackとattendance details保持を確認。legacy file deletion故障注入でもDB cacheを保つこと、正常削除後のlegacy再importがないことを確認。 |
| C11 | 保留・記録のみ | 現行targetは`net11.0-android`のみ。iOS privacy manifestのUserDefaults declarationはコメントアウトされ、アプリはPreferences APIを使用。iOS target、法的適合、理由コードを今回変更せず、将来iOS配布前の確認事項に記録。 |
| C12 | 修正 | schedule/test stub共有AppData rootを所有するxUnit collection fixtureを追加。関連suite完了後、該当DB poolを閉じ、UUID付きの自身のrootだけ削除。全C# suite前後の`OneRugbyNavi2-tests-*` root一覧を照合して新規残留がないことを確認。強制kill後のcleanupは保証しない。 |
| C13 | 修正 | 性能harnessに所有TEMP root registryを導入し、top-level `using` scopeで例外・正常終了時に自身のSQLite pool/rootを整理。cleanup failureはstderrに報告し元例外を置き換えない。`--verify-temp-cleanup`で一時DB用root生成後に意図的例外を投げ、scope終了後の削除を確認。強制killは対象外。 |
| C14 | 修正 | v2 shard JSON rootがobjectでない場合をpath付きvalidation errorにする。実CLIでarray/null/string/numberを検査し、nonzero、`INVALID`、対象path、tracebackなしを確認。 |
| C15 | 修正 | v1 validatorにcatalog path引数を追加。`registrationCategories`はnullを従来どおり空として許容し、scalar collection、null/scalar rowをplayer名とindex付きエラーにする。コピーした合成catalogを通じた実CLIでnonzero・tracebackなしを確認。実データは変更していない。 |
| C16 | 修正 | 同revision no-op前にmanifest参照shardを出力root内でresolveし、存在・全byte一致を確認。欠損・同サイズ改変・size違いは明示拒否し、ファイルを自動修復/削除しない。正常no-op、孤立ファイル維持、同revision別内容、revision退行も実CLIの一時releaseで確認。 |
| C17 | 修正・履歴は維持 | 7組のperformance JSON/CSVを照合。全組でsummary列とCSV列は一致するが、migration 100行は177,160 bytes対detail 173,040（差4,120）、1000行は4,707,312 bytes対detail 0。7組で同じ履歴値。正しい過去値を推測せず変更しない。原因は`Measure`が全反復最大bytesと最後のdetailを別々に記録していたこと。今後は最大値を出したdetailを保持し、detail内`database-growth-bytes`とsummary値の不一致を出力前に拒否するguardを追加。synthetic一致/不一致fixtureを実行。全性能benchmarkは再実行していない。 |

## 独立レビューで追加確認した修正

Superpowersのrequesting-code-review手順に沿った独立レビューで、試合詳細画面の観戦予定一意性判定がDivision 1〜3だけの候補集合を数え、Replacement/Otherでは一意でも候補数0になり操作が無効化されることを確認した。さらに同カテゴリ内の重複も検出対象から漏れていた。`AttendancePlanFixtureMatcher.HasUniqueScheduleIdentity`へ識別判定を集約し、日程画面は5カテゴリ全件、ホーム画面はシーズン全件を渡す。Replacement/Otherそれぞれの一意/重複を検証するTheory testを追加した。保存済みプラン詳細の明示操作は既存のstored plan key経路を維持。最終全suite/buildで回帰確認済み。

## 主要検証

- C#全suite / coverage: **448 passed / 0 failed / 0 skipped**（revision 11候補manifestによるcandidate integration test込み）。Coverage: Combined 85.2% lines / 70.3% branches; Core 92.9% / 77.6%; Infrastructure 80.4% / 63.7%。
- Python suite: 29 passed / 0 failed。revision 11 v2 validator: 成功、2026-27 revision 11、1,451 players、27 teams/shards。
- 既存v1 catalog validator: exit 1（1446 players、27 teams、7492 sources、2 errors、0 warnings）。Batch 18開始SHAのvalidatorとデータを隔離比較して同じ2件を再現。代表歴データの出典帰属不足が残っているが、公式選手データ変更禁止のため修正しない。
- `dotnet format analyzers ... --verify-no-changes --no-restore`: 成功。NuGet直接・推移脆弱性検査: vulnerable packageなし。
- Clean Debug build / single-node Release APK publish: 成功、各0 warning / 0 error。Release APK SHA-256 `59fbb307eccb1e4d68f10962b0457882ac46bf5a34dd84d8ec3eba97ddba4f6d` (32,596,394 bytes)。APK artifact/収録物確認: [`apk-artifact-license-batch-19.md`](apk-artifact-license-batch-19.md)。
- PerformanceHarness: 最終コードからbuild成功、0 warning / 0 error。`--verify-temp-cleanup`と`--verify-measurement-consistency`のself-check成功。全性能benchmarkは実行していない。
- coverage詳細: [`coverage-batch-19.md`](coverage-batch-19.md)。APK/notice詳細: [`apk-artifact-license-batch-19.md`](apk-artifact-license-batch-19.md)。

revision 11候補は読取専用のtest inputとしてのみ使用し、製品データやrelease artifactへ反映しない。

## 制約

実Android端末、画面操作/TalkBack、配布署名鍵、正式配布、実端末のWAL/電源断/backup復元は今回検証しない。MAUI画面の自動UI実機検証も未実施。GitHub Actions、PR、merge、releaseを実行しない。

最終Debug build直前の一度のMSBuildプロセスは診断なしで終了したため、`-m:1 -v:normal`で再実行して成功した。最終Release publishも一度linker中に診断なしで終了したため、`-m:1 -nodeReuse:false -p:UseSharedCompilation=false -v:minimal`で再実行して成功した。原因は特定できていないため、成功した最終再実行結果と併記する。`dotnet clean --no-restore`はCLI非対応flagで拒否されたが、通常の`dotnet clean`でcleanを実施した。

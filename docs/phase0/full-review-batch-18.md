# Batch 18 独立監査結果

対象SHA: `6daf044a439bb0de7ba98b09372bed34c3d02e0d`。各指摘の確度は本文ごとに記載し、静的候補、合成再現、文書artifact不整合を区別する。

## C01 日程保存キー衝突

`Infrastructure/OneRugbyNavi2.Infrastructure/ScheduleSqliteRepository.cs:663` のfixture行挿入はmatch ID、コード、それ以外は日時・チーム連結をキーにする。`ScheduleFetcher.cs:688` は曖昧な試合行を残すため、異なる試合が同じキーを持つ入力ではUNIQUE制約によるトランザクション全体のロールバックが考えられる。表示データは取得済みでも新しいキャッシュの保存が失敗する可能性。暫定P1候補、実証後に影響評価。独立担当の指摘をコードで照合したが制約と再現fixtureの検証が必要。キー設計を見直し、曖昧な行を維持しつつ衝突しない保存・他カテゴリ保全をテストする。

## C02 3世代目の選手shard容量

`PlayerCatalogDistributionService.cs:394` はactiveとprevious双方のshardを保護し、同:414以降で32 MiB予算を超える場合に失敗する。各世代が大きく互いに異なると第三世代への更新が容量不足で拒否され得る。旧世代は保持されるためデータ消去とは区別する。暫定P2候補。実データ規模、再現と保護shardの必要性を検証し、安全な容量・世代退避方式を検討する。

## R01〜R08（Batch 17独立レビュー項目の全体監査時点での整理）

対象固定treeの製品ソース368件を全件読了し、Batch 17の変更範囲と関連呼出経路も台帳から照合した。Batch 17の実装・テスト報告は[`batch-17.md`](batch-17.md)に記録されている。ここではその当時の検証結果を履歴として参照し、今回再実行した結果とは扱わない。

- **R01 URL経由画像:** Batch 17記録では未検証URLを渡す表示経路を除去。現行固定treeの画像表示/取得経路を読み、検証済みcache・同梱画像・badge fallback、host/redirect/size/signature境界を確認。今回、画像通信と実機描画は未実施。
- **R02 player envelope上限:** Batch 17記録ではactivation前の32 MiB上限および境界・retry試験を実施。配信実装・テストを読了。今回のsuite/候補データvalidatorは未実行。
- **R03 観戦予定原子更新:** Batch 17記録では1 SQL更新とDB異常系を検証。Repository/呼出UI/テストを読了。今回DB異常系を再実行していない。
- **R04 日程refresh世代競合:** season/generation/token経路とSQLite commit境界を読了。過去に関連単体試験あり。MAUI画面遷移・実端末の競合受入は未確認。
- **R05 選手検索cancel復帰:** cancel/generation/画面離脱後の読込経路を読了。過去報告は一覧保持・復帰再検索。今回UI操作/全suite未実施。
- **R06 seed/backup論理検証:** seed/backup validate/replace/restore経路と異常系テストを読了。Batch 17の過去検証は参照のみ。今回DB置換suiteは再実行していない。
- **R07 backup世代保持:** 検証済み世代だけを保持するcleanup経路とテストを読了。ファイルシステム権限/OS故障系は未確認。
- **R08 SQLite役割記述:** `docs/phase0/current-specification.md`および端末引継ぎ文書を読み、reference seed DBとschedule/user DBの役割を分離した記載を確認。実端末backup/restore動作は未確認。

今回の全体静的監査で、これらの指摘に追加する確定回帰は見つからなかった。これは各過去テストの再実行や実端末受入を意味しない。

### C02 条件の訂正（r2独立レビュー）

全695行の確認では、新規世代shardはprotected集合に入らず、次shard保存時に削除候補となる。したがって3世代合計が32 MiBを超えるだけでは失敗を意味しない。active/previousの保護shardと今回保存するshardだけで予算を超え、削除可能な残りが尽きた場合等に拒否する。取得済みbytesはメモリにあり、activationされるenvelopeに全カタログを収める。途中で削除されたshardは後続で再取得されうる。実データと合成再現は未確認。上限撤廃や保護データの無条件削除は提案しない。

## C03 backupのmtime順（条件付き、P2候補）

`LeagueOneDatabase.cs:278`と`:300`は作成世代やDBのversionではなくファイルmtime順で復元候補および保持2世代を決定する。mtimeが逆転・同値となった場合に、旧世代を優先または新世代を削除する可能性がある。通常動作での発生・実際の復元データへの影響は未確認。isolated fixtureでmtime逆転・同値を作り、version・復元結果・保持世代を比較する。整合確認済み世代の選択規則を明確化し、破損/復旧時に削除しない条件を維持する。

### C01 SQLite制約の限定検証（r2）

Repository全750行を確認。`schedule_fixtures`のPRIMARY KEYはseason/category/match_key、`CommitFetchAsync`は同一transaction内でsnapshot更新とfixture挿入を実行する。Pythonの隔離memory SQLiteで同じ複合主キーの重複を挿入するとIntegrityErrorとなりrollback後に旧snapshotとattendanceが残ることを確認した。これはSQLiteの制約動作の再現であり、実Repository/Fetcher経由の再現ではない。実入力が同一キーを発生するかも未確認。

### C01 製品Repository試験と取得経路（継続）

既存 `Fixture_insert_failure_rolls_back_snapshot_and_preserves_previous_data` を実行し、製品 `CommitFetchAsync` に同じIDの2行を渡すとSQLite例外となり旧snapshotが残ることを確認（1成功）。複数カテゴリやattendance同時保全はこの試験では確認していない。独立担当が `ScheduleFetcher.cs` 全1147行を実読。IDなしで同一の対戦・日付・kickoffを持つ年間表3行は `ScheduleTableParser.cs:88`、`ScheduleFetcher.cs:393` と `:688` の曖昧判定を通り保持され、保存のfallbackキーが衝突しうる。異なる対戦で同一MatchCodeを持つ場合も保存キーに衝突しうる。年間表からRepositoryまで通した合成実行・現行公式ページでの発生は未確認。

### C01 製品経路の合成再現（継続checkpoint 4）

固定SHAの隔離worktreeに一時試験を作成し、ID/コードなし、日時と対戦が同じ年間表3行の合成HTMLを `ScheduleTableParser.Parse` → `MergeRegularSeason` → `CommitFetchAsync` に渡した。3行を保持した後、2行目のfixture INSERTでSQLite例外となり、先行D2を含むtransaction全体がrollback。旧D1/D2 snapshotと観戦予定のseat/noteが保持された。試験は1成功、ファイルはworktreeごと除去。実際の公式HTMLでの発生は未確認。

## C04 起動時cache読込と手動refreshの競合（P2候補・静的）

`MainPage.xaml.cs:113-142` の `InitAsync` はcache読込await後にgeneration確認をせず、画面や選択シーズンを更新した後、新しいrefreshを開始する。初期読込中に別のrefreshが先に開始・完了した場合、古い初期cache表示や後発の初期refreshがユーザー操作を上書きする可能性がある。遅延cacheと先行refreshのUI harness再現は未実施。初期処理も同じ世代/取消制御に統合し、ユーザー操作後の古い初期結果を無効化する案を検討する。

## C05 選手画面離脱中の初回読込完了（P3候補・静的）

`PlayersPage.cs:187-200,203-212,215-249` では初回読込中に画面を離れても、読込完了後に旧ページ上で検索・自動更新が始まり得る。共有カタログ更新の継続は意図的な可能性があるため、動作を障害と断定しない。表示状態を明確にして、旧画面のUI反映と不要な自動開始を避ける選択肢を検討する。実機のイベント順序・影響は未確認。

## 継続 checkpoint 5

基準treeのCore 16ファイル（お気に入り解決、画像ヘッダー/寸法検証、試合モデル、選手manifest/catalog parser/cache/search/registration/history、配信モデル等）を全行実読。ScheduleViewModelと関連Core 11ファイルも全行確認し、MainPage/MatchDetail/Attendance/TeamCatalog/Logo等の呼出元を検索。該当Coreテストの有無と主な呼出箇所も照合した。今回の範囲で新規の再現可能指摘は未確定。台帳実読41/368、未確認327。全テスト実行は指示書の固定targetでの全体完了時に扱い、今回未実施。

## 継続 checkpoint 6

Core残り5ファイル（SeasonCatalog、SecondaryNavigationMenu、TeamLogoCatalog、VenueNameResolver、Core csproj）を全行実読し、全アプリソースで呼出箇所を検索。27チーム/3ディビジョン/alias、future season logo fallback、season URL形成、nav item重複除外、venue辞書 fallbackとDEBUGログ、InternalsVisibleTo/target frameworkを確認。対応する既存テストの有無と主なassertを検索し、今回範囲で新規の確定指摘なし。累積実読46/368、未確認322。

## 継続 checkpoint 7

TeamCatalogFetcher/TeamCatalogParser/TeamIndexParser全3ファイルを全行実読。season gate、manifestの季節・revision・division・ID整合性、HTTP deadline/response上限、redirect無効の呼出元設定、cache TTL・complete membership・fallback、HTMLのdivision/ID/公式リンク/logo URL処理を確認。既存のparser/fetcher concurrencyテスト参照も検索。今回範囲で新規の再現可能指摘は確定せず。累積実読49/368、未確認319。

## 継続 checkpoint 8

App bootstrap/DI、Home/Team/More/Info/Attendance UI、attendance identity/matcher/store、image asset resolver/cache、PlayerCatalogLoaderを全行実読。MAUI lifecycleからRepository/cache/network、座席/メモ端末内保持、URL/image validation・byte/pixel/cache上限とcleanup、async操作抑止を呼出関係とともに確認。今回確認範囲で新規の再現可能な不具合は確定せず。`AttendancePlanIdentity`のprovisional keyは区切り文字を含む任意入力時に曖昧になり得るが、現行公式フィールドでの発生を確認できず、未確定候補として新規登録しない。累積実読65/368、未確認303。

## 継続 checkpoint 9

MatchDetailPage/PlayerDetailPage/PlayerFiltersPage/RankingPageと登録カテゴリ規則、検索文字/MAUI view extensionを全行実読。MatchDetailの日本時間Calendar intent、URL許可境界、観戦予定操作、試合ID照合、ランキングWebView遷移制限・再試行、カテゴリフィルター、出典リンクを確認。R04はコード上JST instantからUnix millisecondsへの変換を再照合し、残るのはOS calendar UI実機の未確認であることを区別。今回の新規確定指摘なし。累積実読72/368、未確認296。

## 継続 checkpoint 10

XAML全6ファイル、共通PageStyles、global type aliasesを全行確認。AppShell TabBarとroute、MainPageのevent binding/data template/accessibility labels、theme resourceのlight/dark対応を照合。6ファイルをXML parserで検査し全件parse成功。今回範囲で新規確定指摘なし。累積実読80/368、未確認288。

## 継続 checkpoint 11

Android/iOS/MacCatalyst/Windows/Tizenのentrypoint 8ファイルを全行実読。Android activity launch/configuration flags/status bar条件、各platformからの共通MauiProgram起動を確認。設定manifest/permissionsは別groupで確認する。今回範囲で新規確定指摘なし。累積実読88/368、未確認280。

## C06 iOS privacy manifestのUserDefaults宣言（条件付き、P3）

**確認済みの事実:** `Platforms/iOS/Resources/PrivacyInfo.xcprivacy:39-48` はUserDefaults API宣言を「Preferences APIを使う場合だけ必要」とコメントに記載している一方、そのdict全体をコメントアウトしている。`MorePage.cs:12-14`、`HomePage.cs:90,158`、`MatchDetailPage.cs:34,620-635`、`MainPage.xaml.cs:927,1051-1052,1248-1254`、`PlayersPage.cs:198,290,336-347` はMAUI `Preferences` APIを使用している。

**適用条件と影響:** `OneRugbyNavi2.csproj:4` の現targetは `net11.0-android` だけなので、現在のAndroidアプリに直ちに影響する問題ではない。iOS targetを復活させ、Privacy Manifestが配布物に含まれる場合に、使用APIと宣言の不整合がApple privacy validation/App Store提出で問題になる可能性がある。iOS向けビルド・提出の実際の拒否は未確認。

**推奨:** iOSを再有効化する時点で、MAUI/SDKの実利用APIを照合してUserDefaults宣言と許可された理由コードを追加する。単にコメント例のreasonを流用せず、実際の用途に合う理由をApple公式資料で確認する。

**必要な検証:** iOS target/packageでmanifestが実際にバンドルされること、Appleのprivacy manifest validatorが通ること、全Preferencesアクセスを含むSDK集約manifestの宣言整合。現段階では実行していない。

## 継続 checkpoint 12

4 project files、solution/global SDK pin、gitignore、Android permissions/backup rules、iOS/macOS/Windows manifestとAndroid native colorsを実読。XML/plist/JSON形式検査は対象14件すべてparse成功。AndroidはINTERNET/ACCESS_NETWORK_STATEのみ、biometric権限はremove指定。database/domainとschedule DB/WAL/SHM/journalをCloud backupとdevice transfer双方から除外し、seat/noteの保存領域を保護する。iOS privacy manifestのUserDefaults項目はPreferences使用にもかかわらずコメントアウト（C06）だが、現target AndroidのみのためiOS再有効化時の条件付きP3候補。累積104/368、未確認264。

## C07 テスト用AppData/TEMP残留（確認済み、P3）

**根拠:** `tests/OneRugbyNavi2.Core.Tests/ScheduleCacheStoreTests.cs:7-11` がプロセス固有の `Path.GetTempPath()/OneRugbyNavi2-tests-{Guid}` を静的AppDataDirectoryとして作る。`ScheduleCacheStoreTests` static constructorは同じrootにSQLite Repositoryを構成し、テストはScheduleCacheStore.SaveAsyncやDB initialization、legacy JSONを作る。test fixture/class終了時に共有rootを削除する処理はない。

加えて `tests/OneRugbyNavi2.Core.Tests/TeamCatalogFetcherConcurrencyTests.cs:14-25,99,141-168,182-339` は同じ `FileSystem.AppDataDirectory/OneRugbyNavi2` にチームindex cacheを作成する。個々のテストでcache fileを削除する箇所はあるが、全テスト経路で共通rootを所有・破棄するfixtureはない。両クラスは `FileSystem.AppDataDirectory` の同一テストstubを共有している。

**発生条件/影響:** suite実行後にプロセス固有TEMP rootおよび残留するSQLite/cache等が残り得る。繰り返し実行で不要ファイルが累積する。製品データの破損ではなく、テスト環境のディスク残留。

**再現:** suite実行の前後で `%TEMP%/OneRugbyNavi2-tests-*` の新規directoryを比較し、test終了後も残ることを確認する（今回実行はしていない）。

**推奨:** class fixture/assembly fixtureで専用rootを作成し、Dispose/DisposeAsyncで接続/SQLite poolingを閉じてrootをrecursive deleteする。parallel testが共有状態に依存しないようroot注入またはtest collection分離も併せて確認する。

**必要な検証:** suiteを複数回実行し、成功/失敗時とも作成root・legacy JSON・SQLite main/WAL/SHMが残らないこと、parallel runが他test rootへ作用しないことを確認する。

## 継続 checkpoint 13

Core helper、match/cache/DB privacy/backup、score/JST/category/search/navigationに関連するテスト20ファイルを実読し、テスト対象実装との対応を検索。正常・境界・異常系とtest fixture lifecycleを確認。C07を記録。全suiteは未実行。累積実読124/368、未確認244。

## 継続 checkpoint 14

PlayerCatalogTests (919行)、PlayerCatalogDistributionTests、PlayerCatalogUpdateTests、ScheduleSqliteRepositoryTestsの全行を確認。revision 11 candidate integration testは環境変数がない場合skipする設計で、全体suite未実行のため実データvalidator通過を今回確認したとは扱わない。サイズ境界、世代保全、HTTP timeout/redirect、revision退行、atomic write、SQLite migration/rollback/attendance詳細保全をテスト契約として確認。Python deduplicator/history normalizer/player-data v2 testsも全行確認。新規確定指摘なし。C07はScheduleCacheStoreTestsに加え、共通FileSystem.AppDataDirectory下へcacheを置くTeamCatalogFetcherConcurrencyTestsも根拠へ追加した。台帳は実読完了142/368、未確認226/368。


## C08 性能計測ツール異常終了時の一時DB残留（静的確認、P3）

**根拠:** `tools/performance/Program.cs:54-61,88-91,143-149,155-159` は計測ごとの一時SQLite directoryと共有migration rootを作成する。通常経路では計測ブロック後の `Directory.Delete` で消すが、directory cleanup全体を囲む外側の `try/finally` がない。途中のfixture assertion、DB/IO例外、revision 11入力検証エラーなどで処理が終了すると、後続のcleanupに到達せずdirectoryがTEMPに残る。`RunV2` 個別のcache directoryにはfinallyがある。

**影響/再現:** 正常完了なら後片付けされる。例外終了した場合にのみ、`onerugbynavi2-b12-sqlite-*` および `onerugbynavi2-b12-migration-*` の残留が想定される。今回、失敗注入での実行再現はしていないため実測ではなく、制御フロー上の候補。アプリデータへの影響なし。

**推奨/検証:** 計測工程全体をfinallyで保護するか、専用一時directory fixtureをIDisposableで所有する。処理途中で意図的に例外を起こし、SQLite接続終了後にmain/WAL/SHMとrootが消えること、正常終了でも結果JSON/CSVは維持されることを確認する。

## 継続 checkpoint 15

`tools/performance/Program.cs`全416行を確認。検索・SQLite初期化/保存・legacy JSON移行・revision 11同期の計測条件、整合性assert、CSV/JSON出力、正常系のTEMP cleanupを追跡。例外時にcleanupを飛ばすC08を追加（実行再現未実施）。新たな製品コード指摘なし。累積実読143/368、未確認225。


## C09 不正なJSON shard rootでvalidatorがtraceback終了（再現済み、P3）

**根拠:** `tools/player_data_v2.py:343-357` は各shardを `json.loads` した後、rootがobjectであることを検証せず `document.get(...)` を呼ぶ。CLI `tools/validate_player_data_v2.py:58-83` の例外処理対象にも `AttributeError` は含まれない。

**再現/影響:** 有効なmanifest/descriptor/path/サイズ/SHAを保ち、shard内容だけをJSON配列 `[]` にしてdigest/path/byteLengthを更新した合成releaseをvalidator関数へ渡したところ、`AttributeError: 'list' object has no attribute 'get'` が再現した。release拒否自体は起こるが、想定する `INVALID: ...` ではなく未処理tracebackになる。検証失敗の内容が不明瞭で、CI/保守者の診断性を落とす。製品アプリのデータ破損ではない。

**推奨/検証:** JSON parse後にroot objectでなければ収集済みvalidation errorとして拒否し、malformed shapeから例外が漏れないよう境界型を確認する。CLIに配列・null・scalar rootのfixtureを加え、すべて非zero終了かつtracebackなしの `INVALID` を検証する。今回は製品/テストコードを変更していない。

## 継続 checkpoint 16

Pythonのカタログ訂正・Shizuoka roster・重複統合・履歴正規化・画像整形・RugbyDB履歴取込、v2 release builder/update/validatorとそれらのテストを全行確認。v2 validatorの不正root例外を合成in-memory releaseで再現しC09を記録。C08は静的制御フロー候補。既存の取得/適用スクリプトはネットワーク実行していない。累積実読155/368、未確認213。


## C10 Legacy catalog validatorの不正nested rowで未処理例外（再現済み、P3）

**根拠:** `tools/validate_player_catalog.py:122-126` は `registrationCategories` を反復し、rowがdictか確認する前に `category.get(...)` を呼ぶ。`main` にも例外処理がないため、壊れたローカルJSONを検証するとtracebackになる。

**再現/影響:** bundled catalogをメモリ上で複製し、1件の `registrationCategories` rowを `null` に置換して `validate()` を呼ぶと `AttributeError: 'NoneType' object has no attribute 'get'`。データの不正自体は検出対象だが、人向けエラー一覧にせずtracebackで終わるため診断性が低い。データ改変・アプリ実行には影響しない。

**推奨/検証:** row typeを明示検査しvalidation errorへ追加。`null`/scalar/malformed collection fixtureで終了コード1、tracebackなし、該当path/rowを含むエラーになることを確認する。今回はファイル変更なし。

## C11 同revision移行ツールが欠損shardを成功扱いする（再現済み、P2）

**根拠:** `tools/migrate_player_catalog_v2.py:32-44` はreleaseを作り直した後、既存manifestと生成manifestが同じrevisionかつ同じ内容なら、shardファイルを調べず「no files changed」で終了する。

**再現/影響:** 出力先を隔離TEMPへ作り、現行bundled catalogをrevision 11で移行してからmanifestの先頭shardを削除し、同一コマンドを再実行。初回・再実行とも終了コード0で、再実行は「Manifest is already at this revision; no files changed.」を表示し、shardは欠損のまま残った。壊れたrelease directoryが正常と誤認され、後続validator/distributionが壊れる可能性がある。実データ配信先を操作した試験ではない。

**推奨/検証:** 同revision no-op前に、manifestが参照する全shardの存在・byte length・SHAを検証する。完全一致ならno-op、欠損/破損時は明示的失敗（または安全に復元する仕様を定義）。正常な同revision no-op、欠損、改変、孤立ファイルを隔離出力で検証する。今回product dataは変更していない。

## 継続 checkpoint 17

cloud setup/doctor/env/coverage群、legacy catalog validator、v1→v2 migration toolを全行確認。既存SDK/環境を変更・再構築していない。C10の不正category row例外を関数呼出しで再現し、C11の欠損shard成功扱いを一時出力でCLI再現。台帳実読165/368、未確認203/368。

## 2026-12-04 監査継続: 履歴バッチ記録

Batch 01設計/レビュー/検証からBatch 17までの19記録を全文確認し、台帳へ反映した。これらは当時の作業履歴として扱い、過去の成功テスト、特定SHAでのコード状態、モデル名・推論強度、候補選手データ、APK/署名、制約を現在の実行状態へ外挿しない。特に過去に「全体レビュー未完了」と記された資料もあり、本監査で現行固定treeを全件確認する要件の代替にはならない。

累積台帳: 299/368 実読完了、69未確認（4途中を維持）。今回確認した履歴資料群について新たな現行製品不具合指摘は追加していない。残りはroot仕様、旧台帳/依存・license・coverage/performance/APK資料、計画・設計記録、CSV/JSON測定成果物。

## 2026-12-04 監査継続: coverage記録

Batch 09–17のcoverage報告9件を全文確認し台帳に記録した。各率は当時のCore/Infrastructure C#計測範囲で、MAUI画面、Android lifecycle、Python実行、データ事実の正しさを包含しない。テスト件数やcandidate manifestの有無も各報告の条件ごとに異なり、単純な時系列比較を品質保証とは扱わない。今回、再実行はしていない。

累積: 308/368実読完了、60未確認、途中4。新たな現行コード指摘なし。

## 2026-12-04 監査継続: root仕様書

`OneRugbyNavi2_SPECIFICATION_UPDATED.md`全1,254行を確認した。旧章にSQLite名鑑、全選手ページ収集、学校集計、選手比較等の未実装計画が残る一方、冒頭で旧計画と現行仕様を区別し、`docs/phase0/current-specification.md`を現行仕様の正と明記している。したがって旧計画のみを根拠に現行実装の不具合とは判定しない。現行スナップショットはBatch 10時点と明示されており、後続履歴資料がその時点以降の補足を持つ。新しい不具合指摘は追加しない。

累積: 309/368実読完了、59未確認、途中4。

## 2026-12-04 監査継続: 依存・APKライセンス・旧レビュー台帳

全123件の復元NuGet package metadata一覧、Batch 10の78 path review ledger、およびBatch 12–14/16–17のartifact license記録を確認した。過去記録はAPK hash、min/target API、ABI、debug署名、notice収録の範囲と残存するDEX/native/assembly-store attributionの限界を明示している。APKが同一hashだった時点・異なる時点を分けて記録し、古いartifact情報を現行の配布物とみなさない。法的な配布許諾や画像権利は確定しない。

累積: 316/368実読完了、52未確認、途中4。今回新たなコード指摘なし。

## 2026-12-04 監査継続: Phase 0引継ぎ・revision11・ライセンス記録

Phase 0-A/A2、revision 11受入、Windows/Android実機引継ぎ、Batch 11 NuGet/Release license記録を全文確認した。記録ではSDK manager/Cloud task persistence、APK Debug署名、端末UI/backup、個別選手事実、完全binary SBOM/notice法的適合などの未確認が区別されている。構造validator通過は事実確認ではなく、revision 11候補は製品ブランチへ採用していない。引継ぎ資料を現在の端末作業承認と解釈しない。

## C12 — 性能artifactのSQLite migration byte集計が不整合（確定した測定資料問題）

**重大度:** P2（測定記録の信頼性。製品機能の障害ではない）
**対象:** `docs/phase0/performance-batch-{11,12,13,14}*.json` と対応CSV 7組、参照する各性能報告
**根拠:** 全7 JSONをparseし、CSVと相互照合した。各ファイルでp50/p95はサンプルのnearest-rank値と一致し、CSVのsummary fieldsはJSONと一致する。しかしSQLite migration 100行で`ExtraBytes`/CSV bytesは177,160、detail内`database-growth-bytes`は173,040。1,000行ではsummary 4,707,312、detail 0。7 JSON全てで同じ不一致がある。現在の`tools/performance/Program.cs`の対象コードは両値を同一の差分式から生成しており、現在ソースでこの不一致を作れない。測定実行時のハーネス版またはartifact加工/転記のどれが原因か、現物記録だけでは特定できない。
**影響:** 時間、allocation、recordsは内部サンプルとJSON/CSVで整合する。一方、migrationのファイル成長量についてはsummaryとdetailのどちらが正しいか確認できず、このフィールドの容量比較根拠に使えない。
**必要対応案:** 次回性能計測を行う際、生成したexe/source SHAを一緒に保存し、1件のmigrationで直前/直後のDB+WALサイズを記録する。JSON/CSV exportの両表示が同一値となる自動検証を追加する。既存履歴の正値は推測で修正しない。

### 性能結果群の検証範囲

Batch 10–15性能Markdown 6件、Batch11–14のbaseline/final CSV/JSON 14件、APK SBOM CSV 2件、license audit CSV、Batch11 file inventory CSVを全レコード読み込み/parseし、重複path、SHA形式、行数、summary/反復データを確認した。SBOM表は34 paths各一意、byte値とSHA形式に異常なし。NuGet license auditは123 package/versionが一意、direct 5/transitive 118、Nuspec license metadataあり。6 packageにNuGet cache内license/notice file欄が空で、SPDX license metadataは存在する。性能14 JSONはいずれも配列件数19/20で、p50/p95はサンプルから再計算した値と一致。C12のbyte fieldは解消せず、legacy SQLite file-growthの過去数値は確定保留。

累積台帳: 346/368実読完了、22未確認、途中4。


## 継続 checkpoint 19 — Superpowers履歴資料の全件確認

残るSuperpowers plans 12件、specs 8件、reports 2件をそれぞれ本文末尾まで読了し、台帳の最終22行を実読完了へ更新した。計画書中の命令・ブランチ方針は各文書の日時付きscope updateや後続仕様で限定された履歴資料として扱い、現在の指示や規範へ昇格させていない。Div2/Div3報告はYakultの公式プロフィール停止による当時の測定値確認限界と、Core test未実施を記録している。これは2026-11-15時点の調査限界で、現在のカタログ値を独立検証した証拠ではない。Div1報告の一次情報間差異も未解決として保持されている。現行コードの追加不具合はこの文書群から確定しない。

**最終台帳:** 固定対象368 pathすべて実読完了、未確認0、途中0。履歴文書も本文確認済み。各文書の記載事項・過去の検証結果を現行動作の証拠には転用していない。

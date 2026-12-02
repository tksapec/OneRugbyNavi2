# OneRugbyNavi2 統合バッチ11 — Cloud定量品質検証・現行仕様・配布ライセンス整理

2026-12-02
開始: codex-work/batch-10 / 62b4b23ac5dd52e9788d8853ee23fbc220e0c55b
保存: codex-work/batch-11
main基準: ef71554180084bbbecc5575c14581e7a434b8f1c
選手データ読取専用: player-data-review/2026-12-02 / 55949e0b6ac47d35fecfc2286908eed0f1d4d57c (revision 11)

## 0. 方針
ユーザー希望: Cloudで可能な作業をすべて完了してからローカルCodexへ引き継ぐ。Batch10で従来の残存93件の全文レビューを完了したとの記録があるため、今回は未完の定量性能測定、重要分岐テスト、仕様・依存ライセンスを中心とする。全レビューの繰返しや新機能の無制限追加は不要。開始時status/HEAD/branch/origin確認、既存作業を破棄しない。適用AGENTS.md、ユーザー指示、docs/phase0/batch-10.md、batch-10-review-ledger.md、file-inventory.md、coverage-batch-10.md、performance-batch-10.md、batch-07-dependencies.md、player-data-revision-11-review.md、docs/player-data-maintenance.mdを確認。
原則GPT-6 Luna・推論強度「軽」、必要時のみ同モデル内で強度を上げ、上位モデルは明示許可。既往の調査・測定・ビルド結果を再利用し、サブエージェント、無関係な再調査、反復全体ビルドを抑える。モデル確認不能は明記。実機がないことを理由に独立したCloud作業を中断しない。
アプリID、MAUI11/.NET11、minSdk24、targetSdk37、ABI、データ保持、固定配信URL、署名設定を維持。選手情報の事実調査・変更・正式配信はChatGPT担当。正式署名、ストア配布、main統合、通知実装は別工程。実機未確認を成功としない。

## A. 性能測定基盤の実装と定量値取得（最優先）
前回は既存検索テスト実行約5.9秒しか取得できず、SQLite/同期の計測器未実装。今回、テスト全体のwall timeを測定結果とすることは禁止。既存テスト・模擬HTTP・一時SQLite・候補revision11を再利用し、純粋.NETの検証専用console harnessまたは明示的計測テスト＋結果ファイルを作成。通常loggerで個別値が消える問題を回避し、stdoutとJSON/CSV等へ実測数値を確実に出力する。通常の単体テストと分離し、速度の絶対値をCI合否条件にしない。追加依存は必要最小限、互換性/ライセンスを確認。Release構成を優先。
- 検索: 既存1,446人fixture、10倍合成14,460人。索引構築、同一検索語の検索、索引再利用、結果件数/正しさを別々に計測。
- SQLite: 初期化/旧JSON移行/既存DB再読込/日程取得/カテゴリ別保存/観戦予定との独立性。テスト用合成レコードと明示した件数、空/通常/大規模データ、DBファイルサイズを記録。実ユーザーDBは使わない。migration前後で件数とデータ保持を確認。
- 選手v2: 初回27shard、変更なし、1shard変更、全shard変更、破損/過大shard再取得、更新失敗時の前世代保持。revision11は固定SHAから読取専用で使用し、合成変更版は一時領域だけ。HTTP handlerで要求回数、manifest/shard別応答バイト、cache hit/reuse、処理時間を計測し、結果のrevision・人数・ハッシュ・復旧を確認。実ネットワーク負荷をかけない。
- ウォームアップと反復回数（原則3回以上のwarmup、10回以上の測定、重いケースは5回以上など合理的な回数を明示）、各回の値、p50、min/max、可能ならp95、割当量/managed memory、DB I/Oまたはファイルサイズ/要求バイト数、測定環境SDK/CPU/OS/構成を記録。非同期のthread跨ぎではGetAllocatedBytesForCurrentThreadの誤用を避け、GetTotalAllocatedBytes等の適切な指標を用い、process全体の値/GC/working setはその意味と限界を明記。測定不能な指標は理由と取得済み指標を報告する。測定値を捏造しない。
- 具体的なボトルネックを発見した場合だけ再現、最小修正、同条件前後比較、回帰テスト。性能劣化を隠さない。Android端末性能とCloud Linux測定は別物。
成果: 再現コマンド、測定用コード、docs/phase0/performance-batch-11.mdおよび小規模な数値CSV/JSON（秘密・個人情報・大量生ログなし）。数値が実際に保存されたことを開いて確認する。

## B. カバレッジの改善と測定精度
Batch09基準 Core行92.6%/分岐76.4%、Infrastructure行78.2%/分岐60.9%、総合84.1%/68.5%。Batch10候補あり84.1/68.5、候補なし83.8/67.5。同じdotnet-coverage 18.12.0、tools/cloud/coverage-maui11.sh、候補あり条件、フィルタを使って比較。Batch10 Coberturaでpackage要素欠落との記録があるため、実ファイルパス/class/assembly等からCoreとInfrastructureの分母・分子を正確に集計する方法を整備（既存レポートを確認し、行や分岐の重複カウントを避ける。取得できない内訳は未取得とする）。既存全テストの再実行だけでなく、低カバー箇所を抽出し、重要な未検証分岐を優先する。
- v2 manifest/shard異常、旧世代復旧、更新中取消・並行操作、サイズ境界、更新失敗・保存失敗、SQLite rollback、部分成功、HTML parser不正入力、日付/状態/同一試合の境界、未来季定義をレビュー結果と結びつけ、根拠付きの失敗検出テストを追加。
- 参考目標Infrastructure分岐70%以上、合計75%以上。数値目当ての形だけのテスト、検証緩和、恣意的除外は禁止。未達の場合は未カバーの重要分岐とCloudで追加できる具体的テストを明記し、可能なら今回中に追加。MAUI画面、Android、Pythonを対象外と明記。モジュール別行/分岐、分母・分子、候補有無、実際の測定コマンド、比較を保存。

## C. 仕様文書42件の整理・逐条レビュー
既往仕様文書42件を現行要求・設計/計画・歴史的実施記録・保守手順に分類し、全件を読み、現行実装と矛盾する規定/手順/旧機能を記録。歴史資料の過去時点の記録は誤りと扱わず、現在の仕様として参照される危険を明確化。旧文書を無断削除・歴史改変しない。過去の全検証を再実行することは不要。
現行仕様の正本を独立文書または既存仕様の明確な現行章として確定。主要要件と実装パス・テスト・未検証状態を対応させる。5タブ、季節選択、日程/結果/ランキング/チーム/選手検索、登録カテゴリ、観戦予定、スコア非表示、JST、オフライン/SQLite/部分取得、v2固定配信URL・revision管理・旧v1 fallback・出典/更新担当、次季の確認済み定義、API24/target37/ABI、セキュリティ制限、バックアップ除外、通知保留、正式署名/配布条件を実装と照合。revision11は技術検証済み・未正式配信、同梱v1は既知2件エラー、製品v2 revision1は既知競合3件と出典不足2件を混同しない。
文書台帳に対象パス、現行/履歴/廃止/未実装/矛盾、必要修正、確認結果を記録。現行資料へ誘導する索引を作る。現行文書/保守手順の誤記・古いコマンド・無効パスを修正。仕様の不一致を見つけた場合、根拠を確認し、本来の要求に反する実装不具合なら再現・最小修正する。

## D. 全依存・配布資産の技術的ライセンス照合
Batch07の123依存一覧、最新restore assets、dotnet list package --include-transitive、実Release APK/AndroidX AAR/native/managed asset、Nuspec・パッケージ内license/noticeを照合。依存の存在とAPK収録を区別し、復元・テスト専用・ビルド専用・製品配布対象を分類。SBOM相当の一覧に名称/バージョン/直接間接/配布対象/ライセンス/SPDXまたは原文/根拠/実APK内pathまたは集約assembly/必要通知/同梱確認/未確認理由を記録。個別componentからAPK内の集約資産へ厳密対応できない場合はその境界を明記し、全件照合と誤報しない。
既存LICENSES.txt、AndroidX LICENSE9件、Glide NOTICE、SQLite、.NET/MAUI runtime、OpenSansフォント等の必要表示を実物/上流一次資料で確認して不足を反映。法的判断が不明な場合は確認事項に分類し、ライセンス上必要と確認できた通知は未対応のまま残さない。実APKへの収録を確認。全依存の確認済/未確認数と理由を出す。新規SBOM依存を無意味に導入しない。
チームロゴ/画像/フォントの出典・出所・公開規約・ライセンス・許諾有無を記録する。サイトで公開されていることを再配布許諾とみなさない。法務/権利者確認の要否を明確にする。画像の無断削除/置換・公開は行わない。法的承認は別工程。

## E. レビュー台帳の整合性と残存リスク
Batch10 ledger冒頭に84 paths/78 paths、テスト41件と既往7件+残存35件等の記載差がある。実際の行数、重複、現行git blob、Batch09の全体確認記録、Batch10の修正後レビューを突合し、正確な現行母数を確定する。全件の再読は不要だが、記録根拠がない、修正後の差分が未確認、漏れていたパスは確認する。今回新規/変更コードは全体または変更範囲をレビューし、既往全文確認と組み合わせて現在の状態を明記。レビュー「完了」は記録上の対象全件確認を意味し、バグなし・実機動作保証ではない。
R01〜26を現状へ更新。Batch10で除去したUSE_BIOMETRIC/FINGERPRINTは維持、APK merged permissions/backup rules/ABIを再確認。既往のセキュリティ修正・データ保護を回帰させない。Cloudで可能な具体的残存課題はA〜Dと併せて対応し、実機必須と混同しない。2027編成が未公開である問題は事実の制約、既往26/28チーム合成テストを再利用。

## F. 最終検証・保存
基準C#391候補あり、Python26、総合84.1/68.5、Debug/Release成功、脆弱性0。変更範囲の対象テスト後、C#全件/coverage（候補あり）/Python全件/必要時v2正式validator/Debug/Release/NuGet監査/APK manifest, ABI, hash, 署名種別, license assets/diff checkをまとめて実行。候補revision11の既往成功を再利用可、配信関連の変更があれば固定SHAで再検証。旧v1の既知2件は別報告、実選手データ修正やコピーはしない。カバレッジ実行と全件テストの重複を避ける。実行していない検証は成功としない。
docs/phase0/batch-11.md、coverage-batch-11.md、performance-batch-11.md、ライセンス照合表、仕様文書レビュー台帳、現行仕様、file-inventoryを更新。生ログ/ベンチ生成物/大容量レポート/個人データ/鍵/APKをGitに追加しない。小規模な集計結果と再現手順を保持。
ユーザーが指示を渡した場合、開始SHAを祖先とするcodex-work/batch-11への通常commit/pushのみ許可。既存同名branchは履歴保護。main、過去ブランチ、codex-instructions、player-data-review、正式player-dataへの変更、force push、merge、PR、release、GitHub Actions起動、APK外部送信禁止。workflow存在時はpush保留。差分、git diff --cached --check、push後remote SHA、mainと選手データbranch不変を確認。作業ツリー状態を報告。
完了報告: (1)性能実測数値と条件・保存先、(2)モジュール別coverage前後、追加テスト、未達理由、(3)仕様42文書の確認数と修正、(4)依存の照合数/不足と対応、法務確認事項、(5)レビュー台帳の正確な母数、(6)自動検証・APK情報・SHA、(7)残課題をCloud対応可能/Cloud環境制約/実機ローカル必須/ユーザー法務データ担当に分類、(8)モデル確認可否。Cloudで可能な作業が残れば具体的な残りを提示し、実機だけの課題になるまでローカルへの引継ぎ完了としない。

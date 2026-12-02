# OneRugbyNavi2 統合バッチ10 — 残存レビューの完遂と品質測定

2026-12-02
開始: codex-work/batch-09 / ebad0e6b65274896a19e497ef55e45277974e2a4
保存: codex-work/batch-10
main基準: ef71554180084bbbecc5575c14581e7a434b8f1c
選手データ読取専用: player-data-review/2026-12-02 / 55949e0b6ac47d35fecfc2286908eed0f1d4d57c (revision 11)

## 0. 方針
Cloudで実施可能な作業をすべて完了してからローカルへ引き継ぐ。Batch09でセキュリティ対策・カバレッジ測定は進展したが、全体レビュー未完の89件が残った。今回は既往の確認済みファイルの無意味な再読や大規模機能追加より、この残件の解消を最優先とする。原則GPT-6 Luna・軽、必要時のみ同モデル内で推論強度を上げ、上位モデルは明示許可。サブエージェント・重複調査・反復全体ビルドを抑える。適用AGENTS.md、既存ユーザー指示、docs/phase0/batch-09.md、file-inventory.md、coverage-batch-09.md、batch-08.md、player-data-revision-11-review.md、batch-07-dependencies.md、docs/player-data-maintenance.mdを読む。開始時HEAD、status、origin、branchを確認し既存作業を破棄しない。
アプリID、MAUI11/.NET11、minSdk24、ABI、既存データ、配信URL、署名設定を維持。正式署名・公開・main統合・通知は別工程。選手情報の事実調査/編集/公開はChatGPT担当。実機未検証項目を成功扱いしない。独立作業は確認待ちで止めず連続実施。

## A. 未完89件の全体レビュー（最優先・実作業）
基準154件のうち全体65、部分30、未確認59。新規9件は全体確認済み。合計163件中74全体確認、89未完（台帳の「その他設定」4件と報告対象母数の関係を確認し、別に漏れがあれば加える）。git ls-filesと台帳を照合し、各ファイルの現行blobを記録。移動・重複・新規/削除・その他設定・platform設定を正確に扱う。レビューを「全体確認済み」とするにはファイル全体を読み、仕様・異常系・依存・安全性・テスト等の適切な観点で評価した根拠が必要。過去の全体確認済みかつblob不変は再利用可。部分確認の旧記録、grep、テスト成功だけでは全体確認としない。
優先順は以下。各群を読み切り、発見事項と対象ファイル、根拠、確認範囲を台帳へ逐次記録。修正・検証が必要な項目を整理し、同一群で完結可能な修正を実施後に次の群へ。修正の繰り返しで未読ファイルの確認を先送りしない。

A1. 部分確認製品24件:
Core: FavoriteTeamLogic.cs, MatchItem.cs, PlayerCatalogDuplicateDetector.cs, PlayerCatalogModels.cs, PlayerCatalogParser.cs, PlayerCatalogUpdateModels.cs, PlayerPositionMatcher.cs, PlayerRegistrationCategoryLogic.cs, PlayerSearch.cs, PlayerTeamHistoryDeduplicator.cs, PlayerTeamHistoryDisplayGroup.cs, RegistrationCategoryRules.cs, ScheduleDateGroup.cs, ScheduleDisplayOrder.cs, ScheduleSemantics.cs, SeasonCatalog.cs, TeamLogoCatalog.cs。
Infrastructure: LeagueOneDatabase.cs, PlayerCatalogDistributionService.cs, PlayerCatalogUpdateService.cs, ScheduleSqliteRepository.cs, ScheduleTableParser.cs, ScheduleViewModel.cs。
App: TeamListPage.cs。
特に配信の原子性/同時更新/復旧、SQLite transaction/migration/rollback、古い応答の破棄、カテゴリの競合・未確認・次季定義、検索索引、状態/日時/同一試合・スコア秘匿を確認。現在の全体確認済み関連ファイルは必要範囲のみ再参照。
A2. テスト35件（部分5、未確認30）: 各テスト本文のアサーション、実製品経路を通ること、失敗時の検出力、独立性・決定性、異常系、fixtureの妥当性を確認。報告中「既存テスト31件」の表現は上の分類と不一致のため台帳から確定する。テスト数を増やすこと自体を目的にしない。
A3. Python/shell保守ツール16件（部分1、未確認15）: 入力/パス traversal・symlink・サイズ・JSON型・異常終了・途中失敗・ファイル原子性・データ破壊防止、再現可能なセットアップを確認。既往報告「17件」と分類に差があるため現行台帳照合。
A4. Android/非Android platform設定の未確認14件、その他設定4件を確認。Androidのみが現行対象であることをcsprojから確認し、非対象platformのテンプレート設定はコード静的確認と実際の対象OSでの検証を区別。無断削除や新platform対応をしない。
A5. RankingPageの再試行・離脱中応答（R22）、AppServices/DI寿命（R10）、全画面スタイル（R14）について既往の全体確認済みファイルも該当経路を読み直し、残件を閉じる。検出した問題は再現テスト→最小修正→対象テスト、重大/高リスク優先。既存動作、互換性、オフライン、データ保護を維持。
レビュー台帳に全体/部分/未確認の数と具体的パス、対象SHA・blob・確認観点を残す。未読のまま「実機必須」に移さない。時間・利用量の制約があれば終了時点と次のパスを正確に報告。Cloudで可能な独立作業は継続する。

## B. 重要な分岐カバレッジ改善
Batch09基準 Core 行92.6%/分岐76.4%、Infrastructure 行78.2%/分岐60.9%、合計84.1%/68.5%。既存カバレッジscriptを再利用し、同じ測定方法・フィルタ・対象で比較。元レポートから低カバーの重要分岐（配信破損/不正manifest/不正応答、旧世代復旧、キャッシュI/O、DB失敗・rollback、同時更新、timeout/キャンセル、HTML不正/部分取得、次季・移籍）を抽出し、Aのレビューに合わせてテスト追加。Infrastructure分岐70%以上、合計75%以上を参考目標とするが、達成のためにテストの質・安全性を下げたり対象を恣意的に除外したりしない。未達時は残存重要分岐と理由を報告。UIやAndroid固有コードを含む全アプリのカバレッジと誤報しない。

## C. Cloudでの性能測定
外部通信なしのfixture/模擬HTTPと一時SQLiteを使い、SQLite日程初期化/旧JSON移行/取得/更新/再起動、選手v2初回同期/変更なし/1シャード変更/全シャード変更/破損復旧を計測。revision11候補は別一時領域で読取専用。測定条件、データ件数、ウォームアップ、反復数、中央値・ばらつき、要求数/転送量、可能なら管理メモリ・割当量・ディスクI/Oを報告。既往の検索索引測定は再利用。実装前後比較が可能な具体的ボトルネックのみ修正し、改善前後を同条件比較。測定用のテストやfixtureを再現可能な形で保存。実Android性能と区別し、外部サービスへ大量アクセスしない。根拠なくキャッシュ上限・タイムアウトを緩めない。

## D. セキュリティ・APK最小権限・ライセンス・仕様
- Batch09追加の4MiB HTTP応答上限、公式origin/redirect制限、ロゴS3制限、Python path/realpath/容量検査、バックアップ除外の実装・回帰テストを維持。実運用に必要な同一origin遷移/正常データの回帰、圧縮応答/上限境界/途中読込/不正redirect、キャンセルをレビュー。追加リスクは再現して最小修正。ロゴ等の正当な取得先を誤って全面禁止しない。
- merged manifestのUSE_BIOMETRIC/USE_FINGERPRINTはMAUI Essentials/AndroidX Credentials推移依存由来。実使用API、manifest mergeの出所、公式manifest merge資料とAndroid権限仕様を確認。アプリが使用せず、除外して依存の動作・ビルドに影響しないと判断できるならtools:node="remove"等の適切な方法で最小権限化。必要性/影響が不明なら無理に除去せず根拠と実機確認項目を記録。merged manifestの全permission、exported components、intent filters、backup/data-extraction-rulesを確認。機能を壊す一括権限削除禁止。
- 依存ライセンス: 既往123件一覧と今回restore/publish assets、APKに含まれる実コンポーネントを照合。managed/native/AndroidX/同梱フォント等のバージョン、ライセンス、NOTICE、著作権表示、実収録ファイル、未確認根拠を追跡可能な形で一覧化。必要な通知を実物に反映。テスト専用ツールと配布対象を区別。ロゴ画像は出典/公開利用規約/配布権の確認可能範囲を整理し、許諾不明は法務/ユーザー確認事項。技術的なライセンス確認と法的承認を区別する。
- R23: 旧仕様全文を実装と照合し、現行仕様の正本を整理。旧設計履歴は保持するが、現行の要求/未対応/旧仕様の区別を明確にし、5タブ/オフライン/日程/選手v2/カテゴリ/観戦予定/スコア非表示/通知保留/API・ABI/データ保守・正式配布条件を正確に記載。過去の報告資料すべてを再監査することを目的にしない。
- UI/UX静的確認: 共通スタイル、長文、タップ領域、色コントラスト、画面状態、読み上げ、ダークモード、ライフサイクル、ナビゲーションをAのレビューと一体化。Cloudで確認可能な具体的欠陥を修正し、画面/実機確認とは区別。
- R20の26/28チーム合成テストは既往成功。2027公式構成が未公開なら再調査を繰り返さず、未来季に関する確認済みロジックと未確認事実を区別。

## E. 検証・保存・報告
基準388 C# / 26 Python、Core92.6/76.4、Infra78.2/60.9、合計84.1/68.5。変更影響に応じた対象テスト後、最終C#全件・Python全件・coverage・Debug/Release・NuGet脆弱性監査・APK manifest/ABI/署名種別・hash・diff checkをまとめて実施。v2 revision11は変更影響がある場合に既存Python/C#検証を再実行、関連なしならBatch08/09結果再利用。旧v1既知出典不足2件と製品v2 revision1の旧A競合3件は選手事実変更なしに解消済みとしない。候補データを製品ブランチにコピーしない。モデル名確認不能は明記。
docs/phase0/batch-10.md、file-inventory.md、coverage-batch-10.md、性能測定記録、依存配布確認、現行仕様、R01〜26の判定を更新。独立変更は可能な範囲で別コミット。ユーザーが指示を渡した場合、開始SHAを祖先とするcodex-work/batch-10への通常commit/pushのみ許可。既存同名branchがあれば履歴保護。main、過去ブランチ、codex-instructions、player-data-review、正式player-data変更、force push、merge、release、PR、GitHub Actions起動、APK外部送信禁止。workflow存在時はpush保留。秘密・鍵・APK・実個人データをGitへ追加しない。差分とgit diff --cached --check、remote SHA、mainおよび選手データbranch不変を確認。
完了報告には(1)レビューの全体/部分/未確認数と対象母数・未確認パス、(2)修正と根拠、(3)coverage前後比較と対象範囲、(4)測定値と条件、(5)権限/ライセンス/仕様の結果、(6)テスト・ビルド・監査・SHA、(7)残課題分類（Cloud対応可能/Cloud制約/実機ローカル必須/ユーザー・法務・データ担当）を含める。Cloudで可能な残件がある限りローカル引継ぎ完了としない。実機・署名・正式配布の未検証を明示する。

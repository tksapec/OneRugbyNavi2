# 仕様・設計文書レビュー台帳（Batch 11）

作業開始時点のtracked Markdown文書48件（ルート仕様書を含む）を確認し、Batch 11追加文書を含む現在のMarkdown文書53件をすべて表に列挙した。仕様・設計・保守手順は現行コードおよび後続の意思決定記録と照合し、規範性、歴史的案、未実装要件、データ公開条件の矛盾を分類した。

| 文書 | 区分 | 判定・整理 |
|---|---|---|
| [`OneRugbyNavi2_SPECIFICATION_UPDATED.md`](../../OneRugbyNavi2_SPECIFICATION_UPDATED.md) — One Rugby Navi2 仕様書 | 旧基本仕様+現行注記 | 旧SQLite/選手比較等の未実装要求を非規範化し、現行仕様へのリンクを追記。 |
| [`docs/phase0/batch-01-design.md`](batch-01-design.md) — 技術・UI設計案 (実装・実機確認前) | 過去のPhase実施記録 | 履歴およびその時点の制約として保持。現行の受入仕様ではない。 |
| [`docs/phase0/batch-01-review.md`](batch-01-review.md) — 統合バッチ01: レビュー途中記録 | 過去のPhase実施記録 | 履歴およびその時点の制約として保持。現行の受入仕様ではない。 |
| [`docs/phase0/batch-01-verification.md`](batch-01-verification.md) — Phase 1-A R13 検証 | 過去のPhase実施記録 | 履歴およびその時点の制約として保持。現行の受入仕様ではない。 |
| [`docs/phase0/batch-02.md`](batch-02.md) — 統合バッチ02: 作業・未完了事項 | 過去のPhase実施記録 | 履歴およびその時点の制約として保持。現行の受入仕様ではない。 |
| [`docs/phase0/batch-03.md`](batch-03.md) — 統合バッチ03 実施記録 | 過去のPhase実施記録 | 履歴およびその時点の制約として保持。現行の受入仕様ではない。 |
| [`docs/phase0/batch-04.md`](batch-04.md) — 統合バッチ04 実施記録 | 過去のPhase実施記録 | 履歴およびその時点の制約として保持。現行の受入仕様ではない。 |
| [`docs/phase0/batch-05.md`](batch-05.md) — 統合バッチ05 実施記録 | 過去のPhase実施記録 | 履歴およびその時点の制約として保持。現行の受入仕様ではない。 |
| [`docs/phase0/batch-06.md`](batch-06.md) — 統合バッチ06 実施結果 | 過去のPhase実施記録 | 履歴およびその時点の制約として保持。現行の受入仕様ではない。 |
| [`docs/phase0/batch-07-dependencies.md`](batch-07-dependencies.md) — NuGet依存パッケージとライセンスメタデータ | 過去のPhase実施記録 | 履歴およびその時点の制約として保持。現行の受入仕様ではない。 |
| [`docs/phase0/batch-07.md`](batch-07.md) — 統合バッチ07 実施結果 | 過去のPhase実施記録 | 履歴およびその時点の制約として保持。現行の受入仕様ではない。 |
| [`docs/phase0/batch-08.md`](batch-08.md) — 統合バッチ08 実施結果 | 過去のPhase実施記録 | 履歴およびその時点の制約として保持。現行の受入仕様ではない。 |
| [`docs/phase0/batch-09.md`](batch-09.md) — 統合バッチ09 実施記録 | 過去のPhase実施記録 | 履歴およびその時点の制約として保持。現行の受入仕様ではない。 |
| [`docs/phase0/batch-10-review-ledger.md`](batch-10-review-ledger.md) — Batch 10 残存対象レビュー台帳 | 過去のレビュー記録 | 記録内の母数誤記を修正。Batch 11開始SHAの完全台帳を別ファイルへ追加。 |
| [`docs/phase0/batch-10.md`](batch-10.md) — 統合バッチ10 実施記録 | 過去のPhase実施記録 | 履歴およびその時点の制約として保持。現行の受入仕様ではない。 |
| [`docs/phase0/coverage-batch-09.md`](coverage-batch-09.md) — Batch 09 テストカバレッジ | 過去の測定記録 | 歴史的測定として保持。Batch 11で新規測定を併記。 |
| [`docs/phase0/coverage-batch-10.md`](coverage-batch-10.md) — Batch 10 テストカバレッジ | 過去の測定記録 | 歴史的測定として保持。Batch 11で新規測定を併記。 |
| [`docs/phase0/current-specification.md`](current-specification.md) — OneRugbyNavi2 現行製品仕様（2026-12-02） | 現行規範 | Batch 11で実装と照合して整理。旧仕様より優先。 |
| [`docs/phase0/file-inventory.md`](file-inventory.md) — Batch 09 コードレビュー対象ファイル台帳 | 過去のレビュー台帳 | 旧カウント/重複の不整合を新しいblob単位CSVで再集計。 |
| [`docs/phase0/performance-batch-10.md`](performance-batch-10.md) — Batch 10 性能測定 | 過去の測定記録 | Batch 10で実測不足、Batch 11の再現可能な計測を追加。 |
| [`docs/phase0/phase0-a.md`](phase0-a.md) — Phase 0-A 調査・引き継ぎ (条件付き、未完了) | 過去のPhase実施記録 | 履歴およびその時点の制約として保持。現行の受入仕様ではない。 |
| [`docs/phase0/phase0-a2.md`](phase0-a2.md) — Phase 0-A2 成果保存と限定確認 | 過去のPhase実施記録 | 履歴およびその時点の制約として保持。現行の受入仕様ではない。 |
| [`docs/phase0/player-data-revision-11-review.md`](player-data-revision-11-review.md) — player-data revision 11 受入検証 | データ候補レビュー | revision 11候補受入れの記録。製品データへの採用/公開ではない。 |
| [`docs/phase0/progress.md`](progress.md) — Phase 0 調査記録 (未完了) | 進捗記録 | 歴史的進捗の位置づけ。 |
| [`docs/player-catalog.md`](../player-catalog.md) — Player catalog data policy — legacy v1 | 旧v1移行/互換手順 | v1 fallback用の歴史的ポリシーであることを追記。v2は保守手順へ誘導。 |
| [`docs/player-data-maintenance.md`](../player-data-maintenance.md) — 選手データ更新・公開手順（ChatGPT担当） | 現行運用手順 | v2独立配信とデータ検証手順。選手事実の変更は対象外。 |
| [`docs/superpowers/plans/2026-09-09-2026-27-season-review.md`](../superpowers/plans/2026-09-09-2026-27-season-review.md) — 2026-27 Season Support and Full Review Implementation Plan | 過去の作業計画 | 作業時点のスコープ記録。現行動作の根拠にはしない。 |
| [`docs/superpowers/plans/2026-09-09-player-team-sync.md`](../superpowers/plans/2026-09-09-player-team-sync.md) — Player and Team Synchronization Implementation Plan | 過去の作業計画 | 作業時点のスコープ記録。現行動作の根拠にはしない。 |
| [`docs/superpowers/plans/2026-10-03-multi-team-favorites.md`](../superpowers/plans/2026-10-03-multi-team-favorites.md) — Multi-Team Favorites and Quick Schedule Filter Implementation Plan | 過去の作業計画 | 作業時点のスコープ記録。現行動作の根拠にはしない。 |
| [`docs/superpowers/plans/2026-10-03-rugby-division-navigation-ux.md`](../superpowers/plans/2026-10-03-rugby-division-navigation-ux.md) — Rugby Division Navigation UX Implementation Plan | 過去の作業計画 | 作業時点のスコープ記録。現行動作の根拠にはしない。 |
| [`docs/superpowers/plans/2026-10-10-player-history-search.md`](../superpowers/plans/2026-10-10-player-history-search.md) — Player History and Search Implementation Plan | 過去の作業計画 | 作業時点のスコープ記録。現行動作の根拠にはしない。 |
| [`docs/superpowers/plans/2026-10-11-player-catalog-accuracy-audit.md`](../superpowers/plans/2026-10-11-player-catalog-accuracy-audit.md) — Player Catalog Accuracy Audit Plan | 過去の作業計画 | 作業時点のスコープ記録。現行動作の根拠にはしない。 |
| [`docs/superpowers/plans/2026-10-11-player-catalog-update.md`](../superpowers/plans/2026-10-11-player-catalog-update.md) — Player Catalog Update Implementation Plan | 過去の作業計画 | 作業時点のスコープ記録。現行動作の根拠にはしない。 |
| [`docs/superpowers/plans/2026-11-01-ui-usability-plan.md`](../superpowers/plans/2026-11-01-ui-usability-plan.md) — UI and Usability Improvements Implementation Plan | 過去の作業計画 | 作業時点のスコープ記録。現行動作の根拠にはしない。 |
| [`docs/superpowers/plans/2026-11-03-global-navigation.md`](../superpowers/plans/2026-11-03-global-navigation.md) — App-wide bottom navigation implementation plan | 過去の作業計画 | 作業時点のスコープ記録。現行動作の根拠にはしない。 |
| [`docs/superpowers/plans/2026-11-03-schedule-polish.md`](../superpowers/plans/2026-11-03-schedule-polish.md) — Schedule polish implementation plan | 過去の作業計画 | 作業時点のスコープ記録。現行動作の根拠にはしない。 |
| [`docs/superpowers/plans/2026-11-15-div1-player-catalog-audit.md`](../superpowers/plans/2026-11-15-div1-player-catalog-audit.md) — Div1 Player Catalog Audit Plan | 過去の作業計画 | 作業時点のスコープ記録。現行動作の根拠にはしない。 |
| [`docs/superpowers/plans/2026-11-15-div2-div3-player-catalog-audit.md`](../superpowers/plans/2026-11-15-div2-div3-player-catalog-audit.md) — Div2 and Div3 Player Catalog Audit Plan | 過去の作業計画 | 作業時点のスコープ記録。現行動作の根拠にはしない。 |
| [`docs/superpowers/reports/2026-11-15-div1-player-catalog-audit.md`](../superpowers/reports/2026-11-15-div1-player-catalog-audit.md) — 2026-27 Div1 Player Catalog Audit | 過去の調査報告 | 当時の証拠として保持。現時点の権威情報にしない。 |
| [`docs/superpowers/reports/2026-11-15-div2-div3-player-catalog-audit.md`](../superpowers/reports/2026-11-15-div2-div3-player-catalog-audit.md) — 2026-27 Div2 and Div3 Player Catalog Audit | 過去の調査報告 | 当時の証拠として保持。現時点の権威情報にしない。 |
| [`docs/superpowers/specs/2026-09-09-player-team-sync-design.md`](../superpowers/specs/2026-09-09-player-team-sync-design.md) — 2026-27 Player and Team Synchronization Design | 過去の設計案 | 当時の提案・受入条件として保持。現行機能と誤認しない。対象の実装済み/撤回/未実装をcurrent-specで明示。 |
| [`docs/superpowers/specs/2026-10-03-multi-team-favorites-design.md`](../superpowers/specs/2026-10-03-multi-team-favorites-design.md) — Multi-Team Favorites and Quick Schedule Filter Design | 過去の設計案 | 当時の提案・受入条件として保持。現行機能と誤認しない。対象の実装済み/撤回/未実装をcurrent-specで明示。 |
| [`docs/superpowers/specs/2026-10-10-player-history-search-design.md`](../superpowers/specs/2026-10-10-player-history-search-design.md) — Player History and Search Design | 過去の設計案 | 当時の提案・受入条件として保持。現行機能と誤認しない。対象の実装済み/撤回/未実装をcurrent-specで明示。 |
| [`docs/superpowers/specs/2026-10-11-player-catalog-update-design.md`](../superpowers/specs/2026-10-11-player-catalog-update-design.md) — Player Catalog Update Design | 過去の設計案 | 当時の提案・受入条件として保持。現行機能と誤認しない。対象の実装済み/撤回/未実装をcurrent-specで明示。 |
| [`docs/superpowers/specs/2026-11-01-ui-usability-design.md`](../superpowers/specs/2026-11-01-ui-usability-design.md) — UI and Usability Improvements Design | 過去の設計案 | 当時の提案・受入条件として保持。現行機能と誤認しない。対象の実装済み/撤回/未実装をcurrent-specで明示。 |
| [`docs/superpowers/specs/2026-11-03-schedule-polish-design.md`](../superpowers/specs/2026-11-03-schedule-polish-design.md) — 日程画面の磨き込み | 過去の設計案 | 当時の提案・受入条件として保持。現行機能と誤認しない。対象の実装済み/撤回/未実装をcurrent-specで明示。 |
| [`docs/superpowers/specs/2026-11-15-div1-player-catalog-audit-design.md`](../superpowers/specs/2026-11-15-div1-player-catalog-audit-design.md) — Div1 Player Catalog Audit Design | 過去の設計案 | 当時の提案・受入条件として保持。現行機能と誤認しない。対象の実装済み/撤回/未実装をcurrent-specで明示。 |
| [`docs/superpowers/specs/2026-11-15-div2-div3-player-catalog-audit-design.md`](../superpowers/specs/2026-11-15-div2-div3-player-catalog-audit-design.md) — Div2 and Div3 Player Catalog Audit Design | 過去の設計案 | 当時の提案・受入条件として保持。現行機能と誤認しない。対象の実装済み/撤回/未実装をcurrent-specで明示。 |

| [`docs/phase0/coverage-batch-11.md`](coverage-batch-11.md) — テスト・モジュール別カバレッジ（Batch 11） | 現行品質測定 | Batch 11テスト/モジュールカバレッジ。 |
| [`docs/phase0/license-audit-batch-11.md`](license-audit-batch-11.md) — NuGet/Android Releaseライセンス照合（Batch 11） | 現行依存監査 | NuGet restore graphとRelease APK license資産の技術的照合。 |
| [`docs/phase0/performance-batch-11.md`](performance-batch-11.md) — Release性能測定（Batch 11） | 現行品質測定 | Release性能ベンチ結果。CSV/JSONを生データとして保存。 |
| [`docs/phase0/spec-document-review-batch-11.md`](spec-document-review-batch-11.md) — 仕様・設計文書レビュー台帳（Batch 11） | 本Batchの全文書台帳 | この表を生成。文書はBatch 11で追加。 |
| [`docs/phase0/batch-11.md`](batch-11.md) — 統合バッチ11 実施記録 | 現行作業記録 | このBatchの実測・レビュー・制約を報告。 |

## 全文照合で見つかった主な不一致

- ルート仕様書は一体型の選手SQLite、選手詳細ページ取得、学校集計、選手比較、独自ランキング、全選手画像配信を計画しているが、現行製品は同梱/独立配信の選手カタログ、検索/詳細、公式ランキング表示であり、その全機能は実装されていない。旧案を未実装と明記した。
- 旧 player-catalog policy は v1 manifestをmainから取得すると記載する一方、現行v2配信はアプリ更新から独立した固定raw endpointとimmutable shardを使う。v1はfallbackと明記し現行保守手順へ誘導した。
- 過去のPlayer-Team Sync設計は独自DB内の全選手profile/photo crawlを含み、後続の製品スコープで撤回されている。歴史的提案としてのみ扱う。
- 旧UI設計/お気に入り/日程polish案は画面要素や操作を提案する。current-specはコードの存在を確認した範囲に限定し、実機動作/アクセシビリティは未確認としている。
- 過去のcoverage/performance資料は指標/母数/未測定が異なる。Batch 11の値と混在しないようBatch単位で分離した。
- 選手カタログ監査計画/調査レポートは事実確認の来歴であり、製品の機能仕様とは区分した。

## 優先順位

1. 製品コード・テスト・`OneRugbyNavi2.csproj`/Android manifestの現状。
2. `current-specification.md`（実装状態を説明する規範文書）および`player-data-maintenance.md`（データ編集・配信の規範）。
3. Batch別報告はそのSHA時点の調査記録。
4. 旧基本仕様、superpowers design/spec、計画は履歴/将来案であり、現行機能・許可・公開方針の根拠にしない。

判定は文章と実装の整合性であり、実機の画面挙動、公式サイトの現在内容、ライセンスの法的助言を意味しない。

# Batch 14 異常系・データ保全とcoverage

## 実行結果

- 全C# coverage run (candidate manifest指定): 413 passed / 0 failed / 0 skipped。全ケースを同一full runで通過。
- Python: 26 passed、7 subtests passed。
- candidate revision 11: Python v2 validatorとC# production distribution validatorがともに有効を確認。2026-27、revision 11、1,451選手、27 teams/shards。候補ファイルは`/tmp`上だけで使用し、製品データにはコピーしていない。
- Coverage (同じCore/Infrastructure module集計):

| Module | Batch13 line / branch | Batch14 line / branch | 変化 |
|---|---:|---:|---:|
| Core | 93.0% / 78.1% | 93.0% / 78.1% | 変化なし |
| Infrastructure | 78.4% / 61.4% | 78.5% / 61.5% | +0.1 / +0.1 pt |
| 合算 | 84.3% / 69.5% | 84.3% / 69.5% | 変化なし |

数値は`tools/cloud/coverage-maui11.sh`による同じmodule include設定。Infrastructure branch 70%目安は未達。新規テスト追加後も分母を含めた全体比率は下がったため、改善したとは扱わない。UI/PythonはこのC# coverage集計外。

## 高影響分岐の検証証拠

| 対象・重要分岐 | 既存/追加テスト | 再現・期待契約と実測 | データ保全・残件 |
|---|---|---|---|
| `LeagueOneDatabase`: 壊れたreplacement seed、置換前のDB保持、失敗後retry | 追加 `Invalid_replacement_seed_preserves_user_data_and_allows_safe_retry` | 一時rootへ正常seedを初期化しprobe table/rowを追加。SQLiteとして不正なseed bytesを別instanceから供給。`SqliteException`、DB SHA-256不変、retry後も同じSHAとprobe rowを確認 | 元seed/DBに触れず比較。valid seedでretryして既存DBが保たれることを実証。manifest途中失敗は既存`Failed_forced_refresh_invalidates_marker_and_retries_assets`がmarker無効化後retryを確認 |
| `ScheduleCacheStore`: 壊れたJSON/未対応schema/legacy、partial状態 | `Legacy_cache_failures_are_classified_and_original_file_is_preserved`、`Missing_cache_is_distinguished_from_valid_empty_data`、`Partial_cache_round_trips_and_full_refresh_clears_partial_flag`、`Partial_refresh_keeps_fresh_rows_when_persisting_cache_merge` | malformed/schema999を分類し元JSON保持。正常emptyとmissingを識別。partial→full状態遷移と新鮮行のmergeを確認 | cache容量・複数legacy file混在・OS permission denyは今回新たに再現していない。隔離/permission制御の再現が必要 |
| `ScheduleSqliteRepository`: fetch失敗/transaction途中失敗/migration/ユーザーデータ | `Failed_category_keeps_previous_rows_and_last_success_while_other_category_updates`、`Fixture_insert_failure_rolls_back_snapshot_and_preserves_previous_data`、`Legacy_import_is_idempotent_and_never_overwrites_sqlite_rows`、`Attendance_plan_preserves_private_details_when_schedule_changes_and_can_be_removed`、`Different_official_match_ids_never_merge_and_missing_ids_use_existing_schedule_key`、schema v1/v2/v3 migration tests | category失敗時は旧payload/last success保持し別category更新。fixture insert failureで前snapshotを再読込。migration二度実行・schedule refresh後のseat/note・異なる公式IDを検証 | 得点ペア/source列は`Fixture_columns_keep_match_identity_dates_status_scores_and_source`で確認。壊れたSQLite field値の任意fuzzは未実施 |
| `PlayerCatalogDistributionService`: cache削除失敗・上限・active generation・retry | 追加 `Failed_shard_cache_eviction_preserves_active_generation_and_retry_recovers` | 32MiB超の実unreferenced fileを作成し、注入した削除I/OがIOExceptionを返すようにする。容量超過を返し、revision7 envelopeとファイルを保持。削除許可後同じserviceで再試行しfile eviction後revision8へ切替、envelope revision8を再読込 | 実ファイル存在/削除を通すfault injectionで、root権限差に依存せず削除成功後のみbudget減算を検証。OS permission bit拒否そのものは再現していない |
| 同service: timeout/旧世代復旧/revision・manifest integrity/restart envelope/可変戻り値 | 既存 `Http_timeout_keeps_the_previous_generation_readable`、`Corrupt_current_envelope_falls_back_to_previous_verified_generation`、`Envelope_catalog_hash_mismatch_falls_back_to_previous_generation`、`Regressed_remote_revision_is_rejected_after_current_generation_is_active`、`Mutated_returned_catalog_is_not_reused_for_a_later_generation`。Batch14追加 `Same_revision_with_different_manifest_is_rejected_without_losing_active_generation` | timeout/error後old revision remains readable、bad current/hashはpreviousへfallback、revision rollbackと同revision異manifest拒否、公開モデル変更は次generationへ持越さない | 同時update共有、shard hash/size/count tamperも既存suiteに証拠あり |
| `PlayerCatalogParser`: typed validationとserialize/parse acceptance | 追加 `Typed_catalog_validation_matches_json_parse_and_roundtrip_contract`、既存 `Parser_rejects_null_or_malformed_nested_collections_without_throwing` / duplicate IDs / invalid dates/category/source tests | 直接TryValidateとTryParseがvalid catalogを受理、JSON roundtrip後も同じplayer IDs。`registrationCategories:null`はJSON入力と型付きdeserializeの両方で拒否し同種error | 既存malformed casesはtyped invalid nested dataを含む。全数値境界の総当たりは未実施 |
| Team index/catalog: invalid cache/HTML/partial/network/season/URI | 既存 `Invalid_cached_snapshot_falls_back_after_network_failure`、`Thin_same_season_response_preserves_complete_cached_division_coverage`、`Catalog_missing_a_division_is_rejected_for_any_season`、`Request_deadline_covers_response_body_read`、next-season partial/manifest tests、`Team_index_accepts_only_internal_team_links`、TeamLogoSourceUrl invalid-scheme tests | 壊れcache+offlineはfallback、薄い同季取得は完全な旧division coverageを保持、次season未確認結果はpartialで未保存、欠落divisionはfallback、body read deadlineでreturn | redirectsと不正base source URIを`TeamCatalogParser`固有入力として直接検査するテストは未確認。固定fixtureで次回対象 |
| `ScheduleFetcher`: empty/unknown/partial/deadline/ambiguous/status/official IDs | 既存 `Annual_schedule_parser_distinguishes_recognized_empty_table_from_unknown_response`、`Overall_deadline_marks_only_the_slow_category_and_keeps_successful_categories`、`Caller_cancellation_remains_distinct_from_overall_deadline`、`Cached_match_normalization_preserves_ambiguous_fixture_groups`、postponed/cancelled/no-cross-date tests、SQLite official ID isolation tests | 正常emptyと未知HTMLを区別。slow divisionだけdeadline errorで他division成功を保持。cancelはdeadlineと別型。曖昧match groupを潰さない。延期試合へ旧scoreを誤適用せず、異なるofficial IDsを統合しない | HTTP redirectの実取得と極端に変化した公式HTMLのライブ再現は行っていない。source networkは呼び出さずfixtureのみ |

## 変更と判断

`PlayerCatalogDistributionService`には内部constructorで削除処理を注入できる点を追加し、公開constructorは従来どおり`File.Delete`を使用する。キャッシュ容量処理の本体は変更せず、削除例外が発生したfile lengthを減算しない既存動作を本物のfilesystem対象で実証した。coverage目安を追って根拠のないbranch追加はしていない。

重要な未確認はOS権限拒否、TeamCatalogParser単体の不正source URI/redirect、任意の破損SQLite値である。Cloud上の今回の成功をAndroid実機/復元受入の代替とは扱わない。

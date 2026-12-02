# Batch 13 C# coverageと異常系確認

`tools/cloud/coverage-maui11.sh`をrevision 11 candidate manifest指定で実行。Core/Infrastructureの全C# suiteは409 passed、0 failed、0 skipped。Python suiteは26 passed、7 subtests passed。revision 11は同じmanifestを使うC#配信統合テストとPython validatorの両方で検証した。

| モジュール | Batch12 line / branch | Batch13 line / branch |
|---|---:|---:|
| Core | 93.2% / 78.2% | 93.0% / 78.1% |
| Infrastructure | 78.6% / 61.5% | 78.4% / 61.4% |
| 合算 | 84.4% / 69.6% | 84.3% / 69.5% |

今回追加した検査は、配信後に呼出元が返却カタログの可変なsource listを変更しても、その変更が次revisionへ持ち越されず、サーバーshardから復元されることを確認する。既存のoversized shard復旧、旧generation維持、rollback拒否、tampered shard拒否、同一revision再利用、全候補revision11検証もsuiteで通過した。Coverageは実質改善しておらず、目安Infrastructure branch70%は未達。

高影響の残存分岐はBatch12記録のとおり: `LeagueOneDatabase`（seed/manifest不整合・rollback/再配置）、`ScheduleCacheStore`（権限/容量/複数legacy file混在）、`TeamCatalogParser`（HTML構造変化と不正source）、`ScheduleFetcher`（timeout・空/部分取得・曖昧fixture）、`ScheduleSqliteRepository`（DB rollback/破損値）等。Cloud rootではdelete-deniedを自然に再現しにくく、今回fault-injection seamは追加していない。今後は復旧後状態とデータ保持を直接検査するケースを優先し、coverage数だけを上げるテストは追加しない。

Cloud Debug/Release buildのcompiler warning/errorは0（Release結果を別記）。VSTestは.NET SDKの`VSTEST_ARTIFACTS_DIRECTORY`未設定警告を表示するが、テスト失敗や製品コード診断ではない。

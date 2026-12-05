# Local 09 実施記録

作業日: 2026-12-05 (JST)

## 対象と結果

- 指示書: `docs/codex/local-09.md`、確認済みSHA `bd496417cc334487c4e99ea32341200c65d5e450`
- 開始: `codex-work/local-08` / `cd6bdece1e9edf91d2755f5db705cb6a960866dc`
- 作業: `codex-work/local-09`
- 実装: 保存済み観戦予定から生成する`Match`にも季節別resolverを通し、Home / 観戦予定一覧 / 日程の各経路でロゴ情報を同じ規則で解決する。既存catalog既定値と不明チーム時のfallbackを保つ。
- 実機: Motorola Edge 40、Android 15 / API 35、arm64、1080x2400。user 0のみAPK更新し、Local09合成予定をUIで作成・編集・解除した。
- リリース判定: **正式リリース不可**。APKはdebug署名であり、データ事実・画像利用権、配信branch等のowner判断が残る。

## 原因・変更

保存予定の`AttendancePlanStore.ToMatch`が`AttendancePlan`からチーム名等を復元する一方、季節別`HomeLogoPath` / `AwayLogoPath`とfallback badgeを設定していなかった。このため、Homeの次回予定や保存予定のfallback detail経路ではScheduleの通常一覧と違う`MatchCard`入力となり、logo pathが欠落した。Schedule cacheに同一fixtureがある場合も、保存予定detail経路が通常の`TeamLogoResolver`でなく既定catalog resolverへ戻っていた。

`AttendancePlanMatchMapper`を純粋mapperとして追加し、保存予定の季節・名称で渡されたresolverを使うようにした。保存予定detailのSchedule cache hitも同じresolverを`ScheduleViewModel.ToMatch`へ渡す。`AttendancePlanPage`は既存`TeamLogoResolver.GetLogoPath`を注入する。予定照合、fixture identity、plan key、保存・削除、更新時刻競合保護、score hiding、DB schema、asset、ネットワーク取得は変えていない。

追加した`AttendancePlanMatchMapperTests`はD2 2026 fixtureの両season logo、注入resolverのseason/name入力、過去season NEC、未公開future Urayasu、不明チームfallback、Schedule converter注入を確認する。TDD REDはmapper未実装時の`CS0103`で失敗、GREENは6 passed / 0 failed / 0 skipped。

## 検証

- C#全suite: 519 passed / 0 failed / 0 skipped。revision 11 candidate manifestをprocess-local環境変数で渡した。
- Python: `python -m unittest discover -s tests -p 'test_*.py' -v`、29 passed。
- `dotnet format analyzers OneRugbyNavi2.sln --verify-no-changes --no-restore`: 差分なし。workspace load warning 1件を出したが、analyzer違反は報告されなかった。
- 4 project (app/Core/Infrastructure/tests) のdirect+transitive vulnerability query: 各0件。
- Android Debug clean/build: 成功、0 warning / 0 error。
- Android Release publish: 成功。SDK 11.0.100 / workload 11.0.100.1、Android API 37/build-tools 37.0.0、JDK 17。SDKはtrim/link最適化後の対象環境試験を促す標準noticeを表示した。全dotnet processで`DOTNET_GENERATE_ASPNET_CERTIFICATE=false`。今回の実機確認はAndroid 15/API35の1台に限定。
- 生成APK: `bin/Release/net11.0-android/com.tksapec.onerugbynavi2-Signed.apk`、31,940,900 bytes、SHA-256 `12F5CF25A4347FD1FA6E0058B0B3A49BFC1BB3E361BA60D0D63BFEBF67345643`。package `com.tksapec.onerugbynavi2`、version 1.0.0/code 10000、min API 24 / target API 37、arm64-v8a+x86_64、署名fingerprint `9a1d8803e3cbb684d32692f2a246a9f8d63f17350855c405e63f56c736bfe8bc`。`LICENSES.txt`は26,425 bytes / SHA-256 `146EDA24ABF115F7839547C6F23737CB8E4E5421C2593E42BD713EE29BF8467C`。両ABIに`libassembly-store.so`を含む。
- APKは`adb install -r --user 0`で更新できた。user 0の既存APKはLocal07 SHA `B3658C588AE60378340E34E38B5B331877610CE77D383C429496AA609767DA2F`、version・debug signer一致。実機観察と範囲は[受入表](local-09-acceptance.md)。
- .NET証明書store fingerprintと既存debug.keystore SHA-256をbuild前後で照合し、不変を確認。

## 選手データ差異

main/Local08 validator × catalogの固定4-way matrixは8 / 2 / 8 / 2 errors、review warningsは全て0。差の原因はvalidatorの緩和ではなく、Local08 catalogで6選手の`sources`に`representativeHistory` claimを7件追加したこと。残る不足はHunter Paisami (`leagueone-124-13738`)とGrant Williams (`leagueone-127-grant_williams`)。field claim存在だけでは各URL内容の裏付けにならず、今回原ページを再検証していない。詳細は[リリース準備記録](release-readiness-local-09.md)。

revision 11 candidateの既存固定manifest SHA-256 `3921D57E6BF2936278E983BD9A976C7E7253B4DE8D249809B11A39B1D1F2EC87`を再確認し、過去Local08の全shard hash/size照合を再利用した。C#全suite中のcandidate integrationも含めた。再配布権、事実確認、未確認category 70件、正式配信branch、正式署名・main統合は別途owner判断が必要。

差異監査用の一時展開は`C:\Users\e1399\AppData\Local\Temp\OneRugbyNavi2-Local09-v1matrix-0c168fdfe06d4e208cf2334fdcac296f`に残っている。Local08でその監査rootの削除が実行環境の実行policyにより拒否されているため、Local09では制約回避による削除を行わなかった。内容は公開v1 catalog、manifest、validator、SeasonCatalog、matrix比較用スクリプト/ログのGit archive展開で、APKや選手個人データdumpは含めない。

今回撮影した画面画像/XMLとinstalled APK hash確認用に端末からpullしたAPKもTempに生成した。完了時に自作ファイルだけを列挙削除しようとしたが同じexecution policyで拒否されたため、削除制約を回避せず残した。対象ファイル名は`OneRugbyNavi2-Local09-*`および`onerugby-local09-installed-base.apk`。Gitには含めない。

## レビュー・残件・Git

独立レビュー: GPT-6 Luna / Lowを明示指定。`cd6bdece...`からLocal09差分、mapper/resolver経路、fallback、fixture identity・保存/解除境界、tests、差異表、APK/リリース記録をread-onlyで確認。Critical / High / Medium指摘なし。

- Low (automated coverage): `AttendancePlanMatchMapperTests`はmapperとgeneric Schedule converterを単体確認するが、`AttendancePlanStore.CreateMatchDetailPageAsync`のcache-hit / fallback各分岐がresolverを渡すこと自体を自動testで固定していない。対象はMAUI app layerでCore-only test projectから直接呼べず、MAUI依存の導入はこの範囲を超えるため実装変更しない。実機でHomeの保存予定カード→detail、More detail (cache hit)を確認し、mapper fallbackはfocused testで確認した。次の関連作業で依存 seamを追加する場合に狭いservice-level testを検討する。
- Low (device state refresh): 予定解除直後にShell stackへ保持されたSchedule detailが古い「解除」ラベルを一度表示。Backしfixture detailを新規表示すると「追加」に更新。操作せず、More/Homeが空であることを維持。独立レビューは画面状態のstalenessと条件付きdelete guardによるデータ保護を確認した。Home/Schedule/More同一状態表示のUX残件として受入表に記録し、根拠なくrelease PASSとはしない。

レビュー担当は端末を操作していない。端末証拠は本作業者が上表の最終APKをuser 0で操作し、画面/XMLとAPK/SHAを確認した記録である。

未確認: Android API 24、font scaling / TalkBack、データ破損や電源断の故障注入、store公開branchへの実通信更新、画像/個人データ再配布権、候補の70件・残り2 claimsの原情報。受入範囲の直接操作は完了したが、保持Schedule detailの一時stale action labelはLow残件として残す。正式release可とはしない。

保存は指定branchへの通常commit/pushに限定し、PR・merge・release・main変更・GitHub Actions実行は行わない。

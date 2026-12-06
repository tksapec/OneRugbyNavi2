# Local 10 リリース準備判定

## 判定

このAPKは個別のdebug署名検証用であり、正式配布の承認対象ではない。Local10のU06 code fixとartifact検証は完了したが、最終APKの画面回帰が未完了のため、通常アプリ受入は完了としていない。正式署名、PR、main統合、正式配信branch、一般配布は行っていない。

## APKと技術検証

- artifact: `bin/Release/net11.0-android/OneRugbyNavi2-v1.0.0.apk`、31,944,996 bytes、SHA-256 `2BA0CD7D6245817DD2DBF725AC8FC679F52597ED4C843E34C5A5B0CFAB9AAD35`。
- package/version: `com.tksapec.onerugbynavi2` / 1.0.0 / code 10000。min API 24、target/compile API 37、arm64-v8a+x86_64。
- debug signer SHA-256 `9a1d8803e3cbb684d32692f2a246a9f8d63f17350855c405e63f56c736bfe8bc`。正式署名ではない。
- backup設定はallowBackupを維持し、APK内backup/data-extraction ruleでdatabaseとSQLite DB/WAL/SHM/journalを除外することを確認。
- LICENSES assetは26,425 bytes、SHA-256 `146eda24abf115f7839547c6f23737cb8e4e5421c2593e42bd713ee29bf8467c`。
- app/Core/Infrastructureのlinked assembly hashを両ABIのassembly-store manifestへ対応づけ、APK内store payloadがbuild outputと一致することを確認。
- 検証: C# 528/0/0、candidate integration 1/0/0、Python 29 pass、analyzer exit 0 (workspace warning 1)、NuGet vulnerability 4 project 0 advisory、Debug clean/build 0 warning/0 error、Release publish exit 0。
- debug keystore、certificate storeに変更なし。APKはuser 0へ署名一致更新され、installed bytes hashがlocal artifactと一致、launchされた。画面回帰は未完了。

## 選手データ・source・logo権利

候補revision 11の固定manifest hash `3921d57e6bf2936278e983bd9a976c7e7253b4de8d249809b11a39b1d1f2ec87`。同一candidateの過去27-shard byte照合を再利用し、今回C# full suiteに含むproduction distribution integrationを実行した。候補は公開review branch上に存在し、正式配信branchは設定されていない。

現候補のseason categoryは1,451件中70件が未確認で、過去categoryを繰越さないUI契約を維持する。既存同梱catalogの2 source field claim不足、個々のsource内容の事実確認、player dataおよびteam logo assetの再配布権/帰属表示も未解決。machine validator passは事実や権利の承認ではない。候補catalog/manifest/shard/URL/assetは変更していない。

U05 resolverのcache-hit/fallback branch testは追加しなかった。MAUI app layerのservice再構成をテスト目的だけで行わず、既存mapper/resolver testsとLocal09の実機確認を参照する。Local10 APKでHome/More/detail両logoを目視確認していないため、この受入証拠は未完了である。

## 次工程の承認事項

1. 個人利用検証APK、公式data/logo配信、一般配布のどの用途かを決める。
2. data/logoの事実確認、配布権、帰属表示、残る未確認category/source claimを承認する。
3. 正式署名鍵と既存debug installからの移行/互換性を決める。
4. 正式配信branch、versioning、データURL、旧版migration/rollbackを計画する。
5. 最終APKでU06の反復画面回帰、逆方向登録/解除、cancel、metadata/favorite保全、関連logo表示を通常UIで再確認する。

## 公開資料の情報保護

GitHub APIでrepository visibility `public`を確認した。現在treeのLocal09受入欄から端末IDとprofile表示名を除き、fixture ID/名称、座席・メモ値を一般表現へ置換した。新規Local10記録にはterminal ID、profile名、host username、実予定値、screen/XMLを含めない。

過去の公開commit/branchに残る記録は変更していない。通常commitで現在treeを直しても公開履歴から既存記載は消えず、履歴書換え、branch削除、visibility変更は別途の承認が必要。Local09画面/XML/pull APKと監査archiveはローカルTemp領域に残存し、実行policyで削除を拒否されたため回避していない。記録へ個別pathや識別値は再掲しない。

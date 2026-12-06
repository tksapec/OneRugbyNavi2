# Batch 13 APK実収録物・ライセンス照合

対象Release APK: `bin/Release/net11.0-android/publish/com.tksapec.onerugbynavi2-Signed.apk`。32,588,202 bytes、SHA-256 `ae4e519b2b930cad8da94be60da995988864414f60d90a17254a9b94e08178cd`。APKはGitへ追加していない。

[`apk-artifact-sbom-batch-13.csv`](apk-artifact-sbom-batch-13.csv)は対象APKから抽出した34件（20 native `.so`、2 DEX、9 AndroidX license entries、2 Open Sans font entries、1 consolidated LICENSES notice）についてpath、サイズ、SHA-256、ライセンス表現、出自根拠、確度を記録する。

## 確認結果

- `apkanalyzer`: application ID `com.tksapec.onerugbynavi2`、min API 24、target API 37。ABIはarm64-v8aとx86_64。
- native 20件のうちSQLite 2件は`project.assets.json`のSQLite 3.53.4 Android runtime assetに対応。System.Globalization、IO.Compression、System.Native、Android Crypto 8件は.NET 11 runtime packの同名ファイルとSHA-256一致。`libmonodroid.so` 2件はAndroid CoreCLR runtime packファイルとSHA-256一致（pack内のファイル名は`libnet-android.release.so`）。`libxamarin-app.so` 2件はRelease build intermediateとSHA-256一致。
- 残る`libassembly-store.so` 2件と`libcoreclr.so`/`libclrjit.so` 4件はSDK/intermediateの個別binary一致を確認できず、runtime family-levelに留めた。
- `classes.dex`/`classes2.dex`はJava binding aggregateとして記録し、class単位のNuGet対応を推定していない。
- AndroidXのAPK内NOTICE 9件をmodule pathとNuGetのBatch11 license metadataに対応づけ。Open Sans font 2件はOFL-1.1。APK`assets/LICENSES.txt`はroot `LICENSES.txt`とbyte-identical、SHA-256 `146eda24abf115f7839547c6f23737cb8e4e5421c2593e42bd713ee29bf8467c`。Batch13でruntime packの`LICENSE.TXT`（MIT、.NET Foundation and Contributors、SHA-256 `cfc21f5e8bd655ae997eec916138b707b1d290b83272c02a95c9f821b8c87310`）が従来のnoticeに明示収録されていないことを確認したため、root `LICENSES.txt`に原文noticeを追加し、再publish後にAPK assetとのbyte equalityを確認した。
- NuGet vulnerability scan（直接・推移依存）は全3 projectで該当なし。NuGet metadata全123件の既存一覧はBatch11の[`license-audit-batch-11.csv`](license-audit-batch-11.csv)を再利用。APK34件はNuGet restore graph全体の網羅を意味しない。
- `apksigner verify`: v2/v3署名の検証成功。署名証明書はCloud Debug certificate（SHA-256 `9d840b5d4d2bac5e53a315284aef5200187a46711ff7dcd80f432ffbe0e0cb51`）であり、配布用署名ではない。
- manifest permissionsはINTERNETとACCESS_NETWORK_STATE、及びアプリ固有の`DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION`のみ。不要権限は本バッチで追加していない。

## 未完了と権利判断

Assembly store内の個別managed assembly、DEX内Java class、残余6 native runtime fileの厳密な出自対応は未完了。完全SBOMとは扱わない。APKは開発用Debug鍵によるもの。画像/チームロゴの出典と権利者許諾はコードやファイル名からは確定できず、本記録は公開許可・法的判断を行わない。正式配布前にユーザー/権利者の確認、最終署名物の再検査が必要。

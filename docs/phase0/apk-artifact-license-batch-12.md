# Release APK実収録物・ライセンス照合（Batch 12）

検査対象は今回の.NET 11 Release publishが生成した`bin/Release/net11.0-android/publish/com.tksapec.onerugbynavi2-Signed.apk`。APKはGitに追加していない。SHA-256 `2ab5ce788d93700a65e35bd388e6d7f0969ce7a3bb2303ff9a030586a5777d7e`、31,904,036 bytes、APK内1,191 entries。`apkanalyzer`でapplication ID `com.tksapec.onerugbynavi2`、min API24、target API37、ABI arm64-v8a/x86_64を確認。`apksigner verify`成功、署名はCloudのAndroid Debug証明書（SHA-256 `9d840b5d4d2bac5e53a315284aef5200187a46711ff7dcd80f432ffbe0e0cb51`）。

## APK実体と対応づけ

[`apk-artifact-sbom-batch-12.csv`](apk-artifact-sbom-batch-12.csv)には、APK内software/library/noticeとして確認した34 entryのpath、byte size、SHA-256、component候補、license表現、根拠、確度を記録。全entryを含むAPK file listingは検査時の`apkanalyzer files list`で1,191件。

- ABI別native library 20 entry: `libe_sqlite3.so` 2 entryは`obj/project.assets.json`の`SQLite/3.53.4` runtime target（android-arm64/x64）へ正確に対応。NuGet metadataはlicense file `LICENSE.txt`で、root noticeにはSQLiteの配布条件を収録。
- 残り18 native `.so`は.NET Core/Mono・Xamarin.Androidのruntime files。APK path/nameでframework runtime familyは特定できるが、artifact pathから個々のSDK pack内binaryへSHA-256一致を確立できないものはCSVでfamily-levelと明記。NuGet 123件の配布物とは別のSDK/runtime-packライセンス確認が必要。
- APKの`classes.dex`/`classes2.dex` 2 entryはAndroid bindingを含むaggregate。class/package単位のDEX attributionを特定できなかったため、AndroidX individual packageへ推測で割当てていない。
- `META-INF/androidx/**/LICENSE.txt` 9件はmodule pathをproject.assets.json中のXamarin.AndroidX binding packageへ対応づけ、Batch11のNuGet license metadata（`MIT AND Apache-2.0`等）と照合。各entry hashをCSVへ保存。
- Open Sans regular/semibold 2 fontsはOFL-1.1をLICENSES noticeで確認。`assets/LICENSES.txt`のSHA-256はroot `LICENSES.txt`と一致 (`9bf2b91bcef8c233e488817b4d63a197b178c622b1f7a39b27747cae30787d49`)。

既存NuGet restore graphの123 package metadata棚卸しは[`license-audit-batch-11.csv`](license-audit-batch-11.csv)を再利用。restore graph 123件全てがAPKに含まれるとは扱わない。APK内のteam logos, player data, seed database, app code/resourcesはlibrary SBOM対象から分離し、権利者の公開許諾を推定していない。これは技術的な構成/notice照合であり、法的許諾やストア配布承認ではない。

## 残件

managed assembliesはAPK assembly store内で、DEXもaggregateのため、個々のmanaged/Java classからNuGet binaryへの完全なSBOM linkは未確立。今後の配布前に、署名済み最終配布物と.NET assembly-store manifest/tooling、Android dependency metadataを使って再照合する。画像/ロゴ権利は権利者またはデータ担当者の確認が必要。

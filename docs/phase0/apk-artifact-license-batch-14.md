# Batch 14 APK収録物・ライセンス照合

今回のRelease buildが生成した`bin/Release/net11.0-android/publish/com.tksapec.onerugbynavi2-Signed.apk`は32,588,202 bytes、SHA-256 `ae4e519b2b930cad8da94be60da995988864414f60d90a17254a9b94e08178cd`。Batch13とAPK全体のhash/sizeが一致するため、APK内34収録対象の詳細一覧は既存[`apk-artifact-sbom-batch-13.csv`](apk-artifact-sbom-batch-13.csv)をそのまま参照する。Batch14の重複CSVは作成しない。

## Batch14再検査

- application ID `com.tksapec.onerugbynavi2`、min API 24、target/compile API 37、ABI `arm64-v8a`/`x86_64`。
- permissionsはINTERNET、ACCESS_NETWORK_STATE、アプリ固有`DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION`。Batch13から変更なし。
- APK内に20 native `.so`、2 DEX、1193 zip entries。`apksigner verify`はv2/v3成功。署名はCloud Android Debug certificate SHA-256 `9d840b5d4d2bac5e53a315284aef5200187a46711ff7dcd80f432ffbe0e0cb51`で、配布署名ではない。
- APK `assets/LICENSES.txt`とroot `LICENSES.txt`はbyte-identical。bytes 26,425、SHA-256 `146eda24abf115f7839547c6f23737cb8e4e5421c2593e42bd713ee29bf8467c`。Batch13で追加された.NET runtime MIT noticeを含み、現行APKに収録されている。
- 直接/推移依存NuGet vulnerability scanはApp/Core/Infrastructure/testの全3 projectでvulnerable packageなし。
- 残るSDK/runtime file名をruntime packs、`obj`、Release Android intermediateで探索し、APKから抽出した`libassembly-store.so` 2件、`libcoreclr.so`/`libclrjit.so` 4件のSHA-256を比較。該当する同名source fileもhash一致fileも見つからなかった。Batch13のruntime family-level対応を超える同一binary証明はない。
- DEXは`apkanalyzer`/`aapt`でAPK構成とmanifestを確認したが、全classからNuGetまでの確実な帰属を得ていない。Assembly store内assemblyの個別帰属も未確定。

完全なSBOM、legal clearance、logo/image許諾、正式署名・release準備完了を意味しない。画像/権利と正式鍵はユーザー/権利者確認が必要。APKはGitへ追加しない。

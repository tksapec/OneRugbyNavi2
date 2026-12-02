# Batch 16 clean Release APK確認

## 対象APK

- `bin/Release/net11.0-android/publish/com.tksapec.onerugbynavi2-Signed.apk`
- `bin/Release/net11.0-android/OneRugbyNavi2-v1.0.0.apk`
- 31,908,132 bytes、SHA-256 `54b71220cfcf24f86b91adf268b05939233e8ec73238111f45d6861e770b6cbb`（両ファイル一致）。
- Debug証明書SHA-256 `9d840b5d4d2bac5e53a315284aef5200187a46711ff7dcd80f432ffbe0e0cb51`。署名検証はv2/v3成功。配布署名ではない。

## Manifestと配信条件

- Application ID `com.tksapec.onerugbynavi2`、version 1.0.0 / 10000。
- min API 24、target/compile API 37。
- ABI `arm64-v8a`, `x86_64`。
- permissions: `INTERNET`, `ACCESS_NETWORK_STATE`、`com.tksapec.onerugbynavi2.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION`。
- app display label `One Rugby Navi2`。

## APK内のライセンス通知

`assets/LICENSES.txt`: 26,425 bytes、SHA-256 `146eda24abf115f7839547c6f23737cb8e4e5421c2593e42bd713ee29bf8467c`。リポジトリの`LICENSES.txt`と一致し、Batch13追加MIT通知も含む。Batch14/15に対するdependency構成変更はなく、全依存SBOMを再作成していない。

APK SHAが旧Batch14/15記録と異なる理由と、linked Infrastructure assemblyからAPK内assembly storeへの対応証拠は[`batch-16.md`](batch-16.md)。native assembly storeの完全な内部assembly SBOMまでは主張しない。

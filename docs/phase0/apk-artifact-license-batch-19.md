# Batch 19 APK実収録物・ライセンス確認

最終ソースのclean Debug buildとsingle-node Release publishから生成した`bin/Release/net11.0-android/publish/com.tksapec.onerugbynavi2-Signed.apk`を確認した。APKはGitへ追加しない。

- APK: **32,596,394 bytes**, SHA-256 `59fbb307eccb1e4d68f10962b0457882ac46bf5a34dd84d8ec3eba97ddba4f6d`.
- `aapt dump badging`: application ID `com.tksapec.onerugbynavi2`, version `1.0.0` / `10000`, min API 24, target/compile API 37. APK includes `arm64-v8a` and `x86_64`.
- APK permissions: `INTERNET`, `ACCESS_NETWORK_STATE`, and app-scoped `DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION`. No biometric permission. This is the merged manifest result.
- `apksigner verify`: v2/v3 successful. Certificate SHA-256 `9d840b5d4d2bac5e53a315284aef5200187a46711ff7dcd80f432ffbe0e0cb51` (Android Debug key; not a distribution signature).
- `assets/LICENSES.txt` is 26,425 bytes and byte-identical to repo `LICENSES.txt`, SHA-256 `146eda24abf115f7839547c6f23737cb8e4e5421c2593e42bd713ee29bf8467c`.
- Source-to-APK lineage: Release app assembly SHA-256 `7b2b9403f7b03f2a7b0e4a13dd16a27ce26428fcf10b8b2a56c4d04876072f8d`, identical in app Release output and the `afterlink` assembly for both ABIs. Release Core DLL SHA-256 `ea6b8ca8b64ee560c4b976aac08cf00781465f8cd1614d5e498f2902b6f2e117`; Infrastructure DLL SHA-256 `770b8ff9b29510feec48b868427e709fdb7c2a3380582056d462f90f3adcb2d9`. The arm64 assembly-store manifest enumerates all three product assemblies. APK `libassembly-store.so` embeds the generated assembly-store payload at file offset 16,384 for both ABIs; extracting that payload from each APK entry and comparing it with the corresponding publish output was byte-identical. This confirms the changed app, Core, and Infrastructure assemblies were packaged.

既存Batch 16〜18のライセンス記録は履歴として参照し、今回未実施の法的評価や完全なbinary SBOMを完了扱いしない。

APK署名は開発用debug certificateであり、正式署名・権利者許諾・ストア配布承認ではない。実機install / UI / TalkBack検証は未実施。

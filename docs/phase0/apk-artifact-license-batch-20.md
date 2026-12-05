# Batch 20 APK artifact and license verification

Final Release output was produced from the clean Batch20 worktree after C18–C20 changes. A subsequent incremental publish of that same Release output completed with exit code 0. The APK is a Cloud verification artifact and is not committed.

- APK: `bin/Release/net11.0-android/publish/com.tksapec.onerugbynavi2-Signed.apk`, **32,600,490 bytes**, SHA-256 `22f75551903355101a3ce48dc8e8798d616f86ba50bb0f5887e0f55a8c67ee0d`.
- Versioned copy: `bin/Release/net11.0-android/OneRugbyNavi2-v1.0.0.apk`, same size and byte-identical SHA-256.
- `aapt dump badging`: application ID `com.tksapec.onerugbynavi2`, version name `1.0.0`, version code `10000`, min API 24, target/compile API 37. APK contains `arm64-v8a` and `x86_64`.
- Merged permissions: `INTERNET`, `ACCESS_NETWORK_STATE`, and app-scoped `DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION`; no biometric permission. These are artifact permissions, distinct from source-manifest permissions.
- `apksigner verify --verbose --print-certs`: v2 and v3 verification succeeded. Certificate SHA-256 `9d840b5d4d2bac5e53a315284aef5200187a46711ff7dcd80f432ffbe0e0cb51` is the Android Debug certificate; this is not a formal distribution signature.
- `assets/LICENSES.txt`: 26,425 bytes, identical to repository `LICENSES.txt`, SHA-256 `146eda24abf115f7839547c6f23737cb8e4e5421c2593e42bd713ee29bf8467c`.

## Changed assembly provenance

SHA-256 is identical across Release output and afterlink output for both Android ABIs:

| Assembly | SHA-256 |
|---|---|
| `OneRugbyNavi2.dll` | `1990ca3872e4cf123ac282314a446a37483711537590799b22afd660a5cb3dff` |
| `OneRugbyNavi2.Core.dll` | `cbf1a025fafa3b697591d04e77a8c8ce9aae30b6d2be9d2435c7ed2c489aef42` |
| `OneRugbyNavi2.Infrastructure.dll` | `c8f1c770741b2a6f16124614cef9650afb2f625b5945475818df2eac5f58d40a` |

The arm64 and x86_64 `assembly-store.so.manifest` files enumerate all three product assemblies. For both ABI entries, extracting APK `lib/<abi>/libassembly-store.so` and locating the generated `obj/Release/net11.0-android/app_shared_libraries/<abi>/assembly-store.so` bytes found an exact byte sequence at offset 16,384. The assembly-store manifest, assembly hashes, payload comparison, APK SHA, package metadata, and identical versioned copy provide source/build/artifact lineage for this verification package.

This does not establish a full binary SBOM, legal approval of every asset, formal release signing, Android installation, or device behavior. Debug/release-signing and distribution rights require the appropriate owner and separate authorization.

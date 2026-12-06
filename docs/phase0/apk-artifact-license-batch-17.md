# Batch 17 clean Release APK・変更反映

## APK

- Publish Signed APK: `bin/Release/net11.0-android/publish/com.tksapec.onerugbynavi2-Signed.apk`
- versioned APK: `bin/Release/net11.0-android/OneRugbyNavi2-v1.0.0.apk`
- 両APKは32,592,298 bytes、SHA-256 `9c1b44c90214aeed11df017310b568506011fda1243b4c86f4f3ab312dd829d0`で一致。成果物は隔離worktree内だけに置き、Gitに追加していない。
- package `com.tksapec.onerugbynavi2`、version 1.0.0 / 10000、min API 24、target/compile API 37、ABI arm64-v8a / x86_64。
- permissions: INTERNET、ACCESS_NETWORK_STATE、AndroidX dynamic receiver用permission。APK署名v2/v3検証成功。証明書SHA-256 `9d840b5d4d2bac5e53a315284aef5200187a46711ff7dcd80f432ffbe0e0cb51`（Android Debug certificate、配布署名ではない）。

## source-to-APKの対応

- 検証ソースSHA `fe69c3fc90e510a39152ef7bc4becf4c113e59a7`。app/core/infrastructure/testの`bin`/`obj`が存在しないisolated worktreeへcheckoutし、restore後、Debug buildとRelease clean/publishを実施。
- `LeagueOneDatabase.cs`、`PlayerCatalogDistributionService.cs`、`ScheduleSqliteRepository.cs`はRelease Infrastructure DLLにcompileされる。DLL SHA-256 `ccd6bbadc9874e6c9188b82212f61f80c527a9e14de17e42cbf8196f6b206b84`は`bin/Release/net11.0/`とarm64/x86_64両方の`afterlink` DLLで一致。linked DLLに`UpdateAttendancePlanDetailsAsync`、`ValidateSerializedEnvelopeSize`、`SupportedDatabaseSchemaVersion`、`CleanupOldDatabaseBackups`を確認。
- Release assembly-store manifestは両ABIで`OneRugbyNavi2.Infrastructure.dll`（93,288 bytes）と`OneRugbyNavi2.dll`を記録。afterlink app DLLのSHA-256は両ABIで`9fd9916e30d4a3791264ad780dc04a1d12856ccc3eff5918bb0d3ddb891659dc`、`_searchInterrupted`および`fallbackSeasonKey`の変更を確認。APKにはarm64 `libassembly-store.so` 5,351,600 bytes、x86_64 5,406,640 bytesを収録し、manifest→assembly-store→APKの連鎖を確認した。
- APK `assets/LICENSES.txt`は26,425 bytes、SHA-256 `146eda24abf115f7839547c6f23737cb8e4e5421c2593e42bd713ee29bf8467c`。repoの`LICENSES.txt`と一致。依存package構成は変更なし。完全なnative assembly SBOMを新規作成したとは主張しない。

APKは実機へインストールしておらず、Android UI表示・起動・WAL/backup restoreを検証したものではない。

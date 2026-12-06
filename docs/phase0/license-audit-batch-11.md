# NuGet/Android Releaseライセンス照合（Batch 11）

## 対象と方法

- 固定された`codex-work/batch-10`開始SHAのAndroid target frameworkに対し、`dotnet list OneRugbyNavi2.csproj package --include-transitive --format json`を.NET 11.0.100環境で実行。5 direct + 118 transitive = 123 unique package/versionを記録した。
- NuGet cache内の各`.nuspec`を読み、license expression/license file/licenseUrl、copyright、projectUrl、同梱LICENSE/NOTICEの実ファイルを[`license-audit-batch-11.csv`](license-audit-batch-11.csv)に記録。依存グラフ全123件にライセンス識別子またはlicense URL/file metadataがあった。package license fileは全件metadataだけでなくnupkgを照合した。
- Release APKを`unzip -l`で検査し、`assets/LICENSES.txt`とAndroidX由来の`META-INF/androidx/**/LICENSE.txt` 9ファイルを確認。APK中の.NET managed assembly bundleおよびnative runtime assetsとNuGet packageを個別対応づける完全なbinary SBOMは今回生成できなかった。
- 検査したAPK: `com.tksapec.onerugbynavi2-Signed.apk`、32,584,106 bytes、SHA-256 `c576f5770c0023e45e7e14a0164f46c515440195218ba4448bd20eeb3f423c05`。APK Analyzerでmin API 24/target API 37、permissionは`INTERNET`、`ACCESS_NETWORK_STATE`、AndroidX dynamic receiver permission。Biometric権限なし。APK signerはCloud Android Debug証明書で、store/publication signingではない。

## 集計

| NuGet metadata | 件数 |
|---|---:|
| `MIT AND Apache-2.0` | 99 |
| `MIT` | 15 |
| `Apache-2.0` | 4 |
| `MIT AND BSD-2-Clause AND Apache-2.0` | 4 |
| license file metadata (`SQLite`) | 1 |
| 合計 | 123 |

`LICENSES.txt`はMIT、Apache-2.0、Open Sans OFL、SQLite Public Domain、Glide等の同梱noticeを記載している。Apache/MITのBindingおよびupstream attributionをAndroidX/SQLite/MAUI等について既存noticeで照合した。manifest merge後のRelease artifactも含め、使わないAndroid biometric permissionsが残っていないことを別途検査する。

## 判定・残課題

- NuGet restore graphでは、metadata欠落のpackageは確認されなかった。依存情報と配布noticeの一覧はCSVで追跡できる。
- 123件はrestore graphであり、123個すべてのNuGet packageがRelease APKにそのまま同梱されるという意味ではない。build-only package、binding package、bundled/trimmed assemblies、native AAR/JAR、framework runtimeの対応は単純なNuGet→APK名前一致では証明できない。
- APKで実際に確認したlicense entryはassets notice + AndroidX 9 LICENSE files。各managed/native assetから依存packageへの完全なSBOM連結、全Upstream NOTICEのバイト単位照合は未完了。ストア公開前にRelease artifact/SBOMを用いた再照合が必要。
- これはメタデータおよびartifactの技術的棚卸しであり、法的助言、画像/チームロゴ権利の確認、一般配布承認ではない。

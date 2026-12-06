# Batch 10 残存対象レビュー台帳

基準commit: `ebad0e6b65274896a19e497ef55e45277974e2a4`. この表は開始時blob SHAと確認結果を記録する78 tracked paths（テスト41・ツール19・他OS設定14・その他設定4）を掲載する。前版の「84 tracked paths」は誤記で、表の実件数と一致しない。コードレビュー対象の残存93件の全リスト（Product 24件は既存台帳のBatch 10追記を参照）としていた。テストファイル41件には既に全体確認済みだった7件を含むため、Batch10での残存35件を全件含み、追加変更テスト2件もレビュー済み。ツールは従来レビュー済み3件を含むため残存16件を全件含む。

| Path | Base Git blob | Status | Review note |
|---|---|---|---|
| `.gitignore` | `15088cdb221c36798a1c541d4e2c84ec6a179ee0` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `LICENSES.txt` | `0fd153ee8418bf57308a9cfd9beced729da80c27` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `Platforms/MacCatalyst/AppDelegate.cs` | `78c4a91affaea71e1cbf42569b9124bc928c9db7` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `Platforms/MacCatalyst/Entitlements.plist` | `2edb2039d5b7d0ffb2c62ab06e549653c8adca9b` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `Platforms/MacCatalyst/Info.plist` | `5b54f4af73c609e04d1ea5a08ff93c073e293680` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `Platforms/MacCatalyst/Program.cs` | `3f3f996d3893a289def479f81c7d00e5e4bee097` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `Platforms/Tizen/Main.cs` | `4399a568c23a837b0c19d8b4836b127d9bfb3633` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `Platforms/Tizen/tizen-manifest.xml` | `e675c4460407d2a41403e98557a496ed4c12d308` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `Platforms/Windows/App.xaml` | `4f38817c8d99a9ebfb3ae6f36556eb4ff648e9c4` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `Platforms/Windows/App.xaml.cs` | `8a39325d6d7b8082c0ab4b21d3c0517362014ae6` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `Platforms/Windows/Package.appxmanifest` | `37f87257248112fb4e9f7d99e57b379775202de6` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `Platforms/Windows/app.manifest` | `397ec01b2820be3b1fa84efe06e6b3cf5cdd22ba` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `Platforms/iOS/AppDelegate.cs` | `78c4a91affaea71e1cbf42569b9124bc928c9db7` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `Platforms/iOS/Info.plist` | `6fb6c47aae9ebe28bf43fac556b4c1039c5c0dcd` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `Platforms/iOS/Program.cs` | `3f3f996d3893a289def479f81c7d00e5e4bee097` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `Platforms/iOS/Resources/PrivacyInfo.xcprivacy` | `d5dba6ee323ccb7ec93a737ff91debb01b5339d7` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `Properties/launchSettings.json` | `4f857936f4f5123afe9f16318741b2adb1d746c4` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `global.json` | `6efe68eb3f245fe6dbc8770fe26dd0fd2e63ff9f` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/AndroidBackupPrivacyTests.cs` | `eb5c8831169247a8cf8033a6f67f3046423a1a03` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/AppInfoCopyTests.cs` | `b70477f607198c30e90bb266dad060f2cb4800cb` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/AttendancePlanFixtureMatcherTests.cs` | `a477c468880a2f1ce5200363f12ddb4fff9e80c8` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/BottomNavigationRouteTests.cs` | `9b85cca3c251e162be06795c8e6aa993bfac0742` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/BoundedHttpContentTests.cs` | `e57f28e9f7a0c6c92e6f5f3db101b906f2347197` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/CacheSizeLimitTests.cs` | `5b963dd14dca419274c9a9221b3335cc45bc2622` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/DivisionSwipeGestureTests.cs` | `a2eeaae5434e4cfb01edc09668498b80d2f19b7a` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/DivisionSwipeNavigationTests.cs` | `5f5eb48404419b73a3cd39f437a0f3af2337c1d5` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/ExternalWebLinkTests.cs` | `33547f0afd492b311b0540fbe2082eaf934ac6d9` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/FavoriteTeamLogicTests.cs` | `50bd29287058fb11f509e1f632e27fa76504f0b9` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/ImageBoundsValidatorTests.cs` | `709443a7629f0f879adad1d474e21f796f7d988c` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/ImageSignatureTests.cs` | `274fc98430a9fa1192a41d294671e6711de71080` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/MatchDataIntegrityTests.cs` | `4357513ef9d437a12f09ad44740b4eb8c927a97b` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/MatchInProgressTests.cs` | `315f185a40aed705b31e066e2448cc0e9996221e` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/MatchJstTests.cs` | `59e6c47c201396ff13dc0d3030c0359386f670a7` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/MatchScoreDisplayTests.cs` | `4a292683557b5d1ca9176028a793cbff7874ecee` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/OfficialRankingUrlTests.cs` | `b126c430b954e00b560da80c36a1534efc63a2a3` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/PlayerCatalogDistributionTests.cs` | `30dda92152567da3fd3bbe8bd6ef7e332aed1cf1` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/PlayerCatalogTests.cs` | `a7e5734f2eee4d68d1b10381b86a44cb575e66fe` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/PlayerCatalogUpdateTests.cs` | `9c1f1a84a9ff966b204532ba646a0b9da4b96ba4` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/PlayerRegistrationCategoryLogicTests.cs` | `3161b3dbe65d6dbdf36bf81da26fa8ec5a1a783c` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/ScheduleAcrossDivisionsTests.cs` | `b6ae4134d827365768291f9425e8834fe1a8eafb` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/ScheduleCacheStoreTests.cs` | `078dbcfa8f28caa04b5b350e7680e5c86fa95fac` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/ScheduleDisplayOrderTests.cs` | `8acf8819fa3f34d8cbc6ff20fff497f43ffb11fa` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/ScheduleParserTests.cs` | `8fe2d69f86e919d4697232b85ecd39d0a52db18a` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/ScheduleSameDayOrderTests.cs` | `77c10ba67bf20d230e1b831cbeb9ff8526b76cc3` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/ScheduleSemanticsTests.cs` | `93fb366a9f2f5b744169a3c982fede7d0cdd4fa8` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/ScheduleSqliteRepositoryTests.cs` | `e8f7e26070d6f44f2542252c2f2b002047754873` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/SeasonAndCatalogParserTests.cs` | `6fac4c6d6a7eaf2275e6778a704a0d5548b45082` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/SecondaryNavigationMenuTests.cs` | `4dbecdf21d277ab1bbddb0531aa5b662da230b27` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/SqliteProviderCompatibilityTests.cs` | `be3979b49b99d3a9dfce9746f89a65cdaa6937d1` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/TeamCatalogFetcherConcurrencyTests.cs` | `b7a2c9a4cf087e699f1b2bbaa17f57569ad7bcce` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/TeamClubPageLinkTests.cs` | `acd0b75107b195917bedd0114fcd4b7f3d83b1a5` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/TeamIndexParserTests.cs` | `625f6fa77c1cb2b522252adb99132bfb5139d1ee` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/TeamLogoResolverTests.cs` | `81759a152c47a54c69f2af4aaac254c39c324621` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/TeamLogoSourceUrlTests.cs` | `ce33a9d362e83b3d8270aabe61254c5536ed99d8` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/TeamOfficialPageLinkTests.cs` | `d19b2b3f1aad636ca94daeda8c233460032d2726` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/OneRugbyNavi2.Core.Tests/TestImageAssetCache.cs` | `22cb4fd4c76fe56125859b69e3510e2bc0992cad` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/test_deduplicate_player_catalog.py` | `ccbb459d4fe08bbfe7d5a99811977f9b3f006c0e` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/test_normalize_player_history.py` | `14880bb9b3ca91ff6289679d0c441ae3d0f29c20` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tests/test_player_data_v2.py` | `0b4ab17f6a5893c957c5d2004ba511923479175e` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tools/audit_player_catalog_accuracy.py` | `ef3d22dac8543b25e36a732e3efab1e8d9d9c03a` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tools/audit_shizuoka_roster.py` | `95e4e214221a323988191eb6b2cc32e7cc1806c8` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tools/cloud/README.md` | `3bbcf21dba3c7ed1952ae6de3838430a015d7b66` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tools/cloud/coverage-maui11.sh` | `0dd932a1d870ec57228693a304a2e7861eb1321b` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tools/cloud/doctor-maui11.sh` | `c6c519846a0b014749c11018771271289bf12696` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tools/cloud/doctor.sh` | `0723556fccea7794cbda6b475b0a40a8c2a99e9c` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tools/cloud/env-maui11.sh` | `cc6daf8ccf98bb47a672a7b6699ed075c853d580` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tools/cloud/env.sh` | `6c99cf72a11a7c63db2762b3177d8732f8ad38bb` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tools/cloud/setup-maui11.sh` | `6919f0326411c4ac8cc364bad2a5aec1ed5a904f` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tools/cloud/setup.sh` | `aec957f6489194b18ea4efbd96de1fce51a9ec52` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tools/deduplicate_player_catalog.py` | `7694029820db5c05753b0b74a90573f9a38ee0df` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tools/enrich_player_history_rugbydb.py` | `ec51c05ae91f5063a2851a5afa1b0b563b4cc0c0` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tools/migrate_player_catalog_v2.py` | `b7ae8684d0f63ff989a4b4ebab6d6bb656db8a7f` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tools/normalize_player_history.py` | `abf9d2fce28f2dd386fd29f66ac3827cefee2eb5` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tools/normalize_player_portraits.py` | `9b3b5d9c09cbbd407bb75f46b568058988f28301` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tools/player_data_v2.py` | `8355879260d9a30b7f96fea32c8fb7db4991a436` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tools/update_player_data_v2.py` | `3b932233bfd69c1da78df7e38e5d34ba0667980d` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tools/validate_player_catalog.py` | `279fcf90dba5df0ebca67c82a7d4677168da5fd6` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |
| `tools/validate_player_data_v2.py` | `21626ff720612c9ef1d74c833c06a219789005de` | 全体確認 | 全文、境界値/異常系、呼出元または生成物との関係を確認。個別具体指摘は本Batch記録に記載。 |

## 指定再確認 (R10/R14/R22)

基準SHAは各Git blob IDで固定。`RankingPage.cs` `4a52f5fc9fdb74d69970f1fd20663ff9db923142` は失敗時に再読込ボタンを出し、ボタンはWebView Reloadを呼ぶ。OnAppearingは初回だけロードする。URLは初回`OfficialRankingUrl.ForSeason`で生成、遷移時は許可URL以外をcancelする。`OfficialRankingUrl.cs` `df13afe508dab641d9027d66b2c2465f3a26224c` はHTTPS・default port・userinfo無し・league-one.jpホスト境界を検査し、関連テスト`b126c430b954e00b560da80c36a1534efc63a2a3`はHTTP、偽suffix、userinfo、非標準port等を拒否する。実機で失敗後のWebView再読込挙動は未確認。

R10: `MauiProgram.cs` `833ac692c0a33737a2573e5487405aa4a20f8b3d` 登録のDatabase、Schedule repository、HttpClient、distribution service、loader、team fetcherはsingleton。`AppServices.cs` `276299f82936b52e39afa1bcd195fd4b0ce62218`はprocess-wide providerを一度設定し、schedule cacheにもrepositoryを渡す。主要利用画面の取得先を再確認。これらのサービスは状態/Cache gateを共有する設計でsingleton整合。`PlayersPage`にはstatic HttpClientもあるが、更新serviceはDI singletonを取得する。過剰な画面別service生成は見当たらない。

R14: `PageStyles.cs` `2eca8ee66926f767fc321da4e5f3d4db07c3aefa`と`Resources/Styles/Styles.xaml` `70685bb01c1ee7c753997b95b9a8d4b910cc4c65`を比較。XAMLは全般のButton/Label/Border基礎style、C#はテーマごとのcolor・カード/section/操作部品を提供し、責務が完全重複しているとはいえない。各page固有の余白・FontSizeは局所指定が残るが、置換は視覚回帰を伴うため本Batchでは改修しない。端末コントラスト/文字倍率は未測定。

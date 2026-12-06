# Batch 09 コードレビュー対象ファイル台帳

> **台帳の現行性:** 本文はBatch 09の基準ツリーを記録する歴史資料であり、そのTracked files数や重複行を現行母数に使わない。Batch 10開始時点の319 pathsをblob SHA単位で一意に記録した [`file-inventory-batch-11.csv`](file-inventory-batch-11.csv) を最新の正本とする。Batch 11開始時点のMarkdown文書一覧と規範優先順位は [`spec-document-review-batch-11.md`](spec-document-review-batch-11.md) を参照。

基準ツリー: commit `a95fbbc8615af044f74cf469b8f404498efd02cf`（作業差分を含まない開始SHA）。全tracked fileを`git ls-files`から採取。レビュー対象ファイルは実際に本文全体を読んで初めて「全体確認」とする。検索・テスト・構造一覧だけでは全体確認にしない。画像・選手事実データはコードレビュー件数に含めず、参照/構造/権利確認範囲を別記する。

Tracked files: **304**. Batch 08の318行の一覧は重複を含み、Gitの実数は304ファイル。

## その他設定 (4)



| Path | SHA-256 (開始時) | Batch 09確認区分 |
|---|---|---|
| `.gitignore` | `00720eb8788a` | 全体確認（Batch 10） |
| `LICENSES.txt` | `74a9ad9e3b91` | 全体確認（Batch 10） |
| `Properties/launchSettings.json` | `12e54b598f07` | 全体確認（Batch 10） |
| `global.json` | `d47ed17fe56b` | 全体確認（Batch 10） |

## 製品C#/XAML (75)

| Path | SHA-256 (開始時) | Batch 09確認区分 |
|---|---|---|
| `App.xaml` | `83679b81e785` | 全体確認（Batch 09） |
| `App.xaml.cs` | `84270c5ce8ac` | 全体確認（Batch 09） |
| `AppServices.cs` | `f4f5475d57a9` | 全体確認（Batch 09） |
| `AppShell.xaml` | `639425449d01` | 全体確認（Batch 09） |
| `AppShell.xaml.cs` | `201a07f83b14` | 全体確認（Batch 09） |
| `AssetImageResolver.cs` | `00308e1026c0` | 全体確認（Batch 09） |
| `AttendancePlanPage.cs` | `fa345e265f7b` | 全体確認（Batch 09） |
| `AttendancePlanStore.cs` | `7169eb9ce243` | 全体確認（Batch 09） |
| `Core/OneRugbyNavi2.Core/AppInfoCopy.cs` | `c45adf6f5cc3` | 全体確認（Batch 09） |
| `Core/OneRugbyNavi2.Core/BottomNavigationRoute.cs` | `cc4b7a3155ee` | 全体確認（Batch 09） |
| `Core/OneRugbyNavi2.Core/DivisionSwipeGesture.cs` | `63a4c156a107` | 全体確認（Batch 09） |
| `Core/OneRugbyNavi2.Core/DivisionSwipeNavigation.cs` | `13db843f3373` | 全体確認（Batch 09） |
| `Core/OneRugbyNavi2.Core/FavoriteTeamLogic.cs` | `fb61c3ae0ff7` | 全体確認（Batch 10） |
| `Core/OneRugbyNavi2.Core/ImageBoundsValidator.cs` | `311931849405` | 全体確認（Batch 09） |
| `Core/OneRugbyNavi2.Core/ImageSignatureValidator.cs` | `0fe74c402fb1` | 全体確認（Batch 09） |
| `Core/OneRugbyNavi2.Core/LeagueOneSyncModels.cs` | `95e632636277` | 全体確認（Batch 09） |
| `Core/OneRugbyNavi2.Core/MatchItem.cs` | `b44252ddf2b9` | 全体確認（Batch 10） |
| `Core/OneRugbyNavi2.Core/OfficialRankingUrl.cs` | `33be7a309b63` | 全体確認（Batch 09） |
| `Core/OneRugbyNavi2.Core/PlayerCatalogCache.cs` | `de7872fcc39d` | 全体確認（Batch 09） |
| `Core/OneRugbyNavi2.Core/PlayerCatalogDuplicateDetector.cs` | `894288911c7b` | 全体確認（Batch 10） |
| `Core/OneRugbyNavi2.Core/PlayerCatalogModels.cs` | `4d3ecd3bf8df` | 全体確認（Batch 10） |
| `Core/OneRugbyNavi2.Core/PlayerCatalogParser.cs` | `e9f5ad2db669` | 全体確認（Batch 10） |
| `Core/OneRugbyNavi2.Core/PlayerCatalogUpdateModels.cs` | `ec211f418dd7` | 全体確認（Batch 10） |
| `Core/OneRugbyNavi2.Core/PlayerPositionMatcher.cs` | `d333e22c3ef2` | 全体確認（Batch 10） |
| `Core/OneRugbyNavi2.Core/PlayerRegistrationCategoryLogic.cs` | `3a92d9e6f36e` | 全体確認（Batch 10） |
| `Core/OneRugbyNavi2.Core/PlayerSearch.cs` | `7e2ecc4dfd9a` | 全体確認（Batch 10） |
| `Core/OneRugbyNavi2.Core/PlayerTeamHistoryDeduplicator.cs` | `d46c88cf11fb` | 全体確認（Batch 10） |
| `Core/OneRugbyNavi2.Core/PlayerTeamHistoryDisplayGroup.cs` | `f609a99b4418` | 全体確認（Batch 10） |
| `Core/OneRugbyNavi2.Core/RegistrationCategoryRules.cs` | `bdd5720dac97` | 全体確認（Batch 10） |
| `Core/OneRugbyNavi2.Core/ScheduleDateGroup.cs` | `519a57f818cd` | 全体確認（Batch 10） |
| `Core/OneRugbyNavi2.Core/ScheduleDisplayOrder.cs` | `e27c2a43f48d` | 全体確認（Batch 10） |
| `Core/OneRugbyNavi2.Core/ScheduleSemantics.cs` | `953024f8d14a` | 全体確認（Batch 10） |
| `Core/OneRugbyNavi2.Core/SeasonCatalog.cs` | `568286298c50` | 全体確認（Batch 10） |
| `Core/OneRugbyNavi2.Core/SecondaryNavigationMenu.cs` | `98883aaea0dd` | 全体確認（Batch 09） |
| `Core/OneRugbyNavi2.Core/TeamClubPageLink.cs` | `64e50ce1185f` | 全体確認（Batch 09） |
| `Core/OneRugbyNavi2.Core/TeamLogoCatalog.cs` | `9b3507412ebc` | 全体確認（Batch 10） |
| `Core/OneRugbyNavi2.Core/TeamOfficialPageLink.cs` | `5dbf8448ef02` | 全体確認（Batch 09） |
| `Core/OneRugbyNavi2.Core/VenueNameResolver.cs` | `da4d212486d3` | 全体確認（Batch 09） |
| `DataModels.cs` | `0136caed1c76` | 全体確認（Batch 09） |
| `HomePage.cs` | `4953023cacb4` | 全体確認（Batch 09） |
| `ImageAssetCache.cs` | `6b5616114508` | 全体確認（Batch 09） |
| `InfoPage.cs` | `7d77e1ef1661` | 全体確認（Batch 09） |
| `Infrastructure/OneRugbyNavi2.Infrastructure/AttendancePlan.cs` | `a20795b5f4c9` | 全体確認（Batch 09） |
| `Infrastructure/OneRugbyNavi2.Infrastructure/AttendancePlanFixtureMatcher.cs` | `4d7e9fb3d9a9` | 全体確認（Batch 09） |
| `Infrastructure/OneRugbyNavi2.Infrastructure/LeagueOneDatabase.cs` | `c29eb45feb4b` | 全体確認（Batch 10） |
| `Infrastructure/OneRugbyNavi2.Infrastructure/LeagueOneSeasonDetector.cs` | `f6e9ee49dd50` | 全体確認（Batch 09） |
| `Infrastructure/OneRugbyNavi2.Infrastructure/PlayerCatalogDistributionService.cs` | `46369525b200` | 全体確認（Batch 10） |
| `Infrastructure/OneRugbyNavi2.Infrastructure/PlayerCatalogUpdateService.cs` | `6fb1aae10da2` | 全体確認（Batch 10） |
| `Infrastructure/OneRugbyNavi2.Infrastructure/ScheduleCacheStore.cs` | `8f778ccc86d0` | 全体確認（Batch 09） |
| `Infrastructure/OneRugbyNavi2.Infrastructure/ScheduleFetcher.cs` | `d12a11db85b4` | 全体確認（Batch 09） |
| `Infrastructure/OneRugbyNavi2.Infrastructure/ScheduleSqliteRepository.cs` | `b27425fdb19f` | 全体確認（Batch 10） |
| `Infrastructure/OneRugbyNavi2.Infrastructure/ScheduleTableParser.cs` | `0cfe65c59f5b` | 全体確認（Batch 10） |
| `Infrastructure/OneRugbyNavi2.Infrastructure/ScheduleViewModel.cs` | `ed1b311c4923` | 全体確認（Batch 10） |
| `Infrastructure/OneRugbyNavi2.Infrastructure/TeamCatalogFetcher.cs` | `8ff917e8d81e` | 全体確認（Batch 09） |
| `Infrastructure/OneRugbyNavi2.Infrastructure/TeamCatalogParser.cs` | `6517d9b0e8c8` | 全体確認（Batch 09） |
| `Infrastructure/OneRugbyNavi2.Infrastructure/TeamIndexParser.cs` | `c452e2c7f9cd` | 全体確認（Batch 09） |
| `MainPage.xaml` | `7f8c63ae3ef6` | 全体確認（Batch 09） |
| `MainPage.xaml.cs` | `7ebedc6c925d` | 全体確認（Batch 09） |
| `MatchDetailPage.cs` | `06b05da944e7` | 全体確認（Batch 09） |
| `MauiProgram.cs` | `4b44543ae931` | 全体確認（Batch 09） |
| `MauiTypeAliases.cs` | `2e304100e326` | 全体確認（Batch 09） |
| `MorePage.cs` | `40667f0ca7b6` | 全体確認（Batch 09） |
| `PageStyles.cs` | `a0fb23f2d6e8` | 全体確認（Batch 09） |
| `PlayerCatalogLoader.cs` | `44d32a2d7924` | 全体確認（Batch 09） |
| `PlayerDetailPage.cs` | `315b6b02b142` | 全体確認（Batch 09） |
| `PlayerFiltersPage.cs` | `4a299f5ea32d` | 全体確認（Batch 09） |
| `PlayersPage.cs` | `7427ae28861f` | 全体確認（Batch 09） |
| `RankingPage.cs` | `d1a1ff84968b` | 全体確認（Batch 09） |
| `Resources/Styles/Colors.xaml` | `af20fca7d1e8` | 全体確認（Batch 09） |
| `Resources/Styles/Styles.xaml` | `18a3d054dfd1` | 全体確認（Batch 09） |
| `TeamListPage.cs` | `d61fd125161a` | 全体確認（Batch 10） |
| `TeamLogoResolver.cs` | `1816313d5722` | 全体確認（Batch 09） |
| `TeamOfficialPageNavigator.cs` | `848ee46e2ac9` | 全体確認（Batch 09） |
| `TextHelpers.cs` | `6243a891f82a` | 全体確認（Batch 09） |
| `ViewExtensions.cs` | `614cde82fbf6` | 全体確認（Batch 09） |

## プロジェクト設定 (4)

| Path | SHA-256 (開始時) | Batch 09確認区分 |
|---|---|---|
| `Core/OneRugbyNavi2.Core/OneRugbyNavi2.Core.csproj` | `4168538b691d` | 全体確認（Batch 09） |
| `Infrastructure/OneRugbyNavi2.Infrastructure/OneRugbyNavi2.Infrastructure.csproj` | `dcd69d84130d` | 全体確認（Batch 09） |
| `OneRugbyNavi2.csproj` | `70bf0e9e9acb` | 全体確認（Batch 09） |
| `OneRugbyNavi2.sln` | `00aabc7ad3ee` | 全体確認（Batch 09） |

## 仕様・開発文書 (41)

| Path | SHA-256 (開始時) | Batch 09確認区分 |
|---|---|---|
| `OneRugbyNavi2_SPECIFICATION_UPDATED.md` | `bba9e831de8e` | 未確認 |
| `docs/phase0/batch-01-design.md` | `eecbcca2ab31` | 未確認 |
| `docs/phase0/batch-01-review.md` | `cac9585cd5b1` | 未確認 |
| `docs/phase0/batch-01-verification.md` | `082d975f0550` | 未確認 |
| `docs/phase0/batch-02.md` | `fc8a018bce24` | 未確認 |
| `docs/phase0/batch-03.md` | `3d7bc892d279` | 未確認 |
| `docs/phase0/batch-04.md` | `9b7a8dbfc677` | 未確認 |
| `docs/phase0/batch-05.md` | `9f5171fd631c` | 未確認 |
| `docs/phase0/batch-06.md` | `7b4d656778b9` | 未確認 |
| `docs/phase0/batch-07-dependencies.md` | `7c243693e546` | 未確認 |
| `docs/phase0/batch-07.md` | `5c25da00e89e` | 未確認 |
| `docs/phase0/batch-08.md` | `3f76946da41d` | 未確認 |
| `docs/phase0/file-inventory.md` | `12a3ac34491d` | 未確認 |
| `docs/phase0/phase0-a.md` | `b14db574a3cf` | 未確認 |
| `docs/phase0/phase0-a2.md` | `3967fc7dcd8c` | 未確認 |
| `docs/phase0/player-data-revision-11-review.md` | `65eb452dd083` | 未確認 |
| `docs/phase0/progress.md` | `029cd26dba0d` | 未確認 |
| `docs/player-catalog.md` | `bc4a23e57022` | 未確認 |
| `docs/player-data-maintenance.md` | `8c27720c6499` | 未確認 |
| `docs/superpowers/plans/2026-09-09-2026-27-season-review.md` | `8f7a1de63d25` | 未確認 |
| `docs/superpowers/plans/2026-09-09-player-team-sync.md` | `74ad2101dd02` | 未確認 |
| `docs/superpowers/plans/2026-10-03-multi-team-favorites.md` | `9df88c9942f3` | 未確認 |
| `docs/superpowers/plans/2026-10-03-rugby-division-navigation-ux.md` | `0c3ee80cf3eb` | 未確認 |
| `docs/superpowers/plans/2026-10-10-player-history-search.md` | `42a71b0837ba` | 未確認 |
| `docs/superpowers/plans/2026-10-11-player-catalog-accuracy-audit.md` | `391a75ac60d7` | 未確認 |
| `docs/superpowers/plans/2026-10-11-player-catalog-update.md` | `3891d4dca562` | 未確認 |
| `docs/superpowers/plans/2026-11-01-ui-usability-plan.md` | `06a47ef2f448` | 未確認 |
| `docs/superpowers/plans/2026-11-03-global-navigation.md` | `b76bb766721a` | 未確認 |
| `docs/superpowers/plans/2026-11-03-schedule-polish.md` | `918e74e21417` | 未確認 |
| `docs/superpowers/plans/2026-11-15-div1-player-catalog-audit.md` | `b4cc7aa34ce3` | 未確認 |
| `docs/superpowers/plans/2026-11-15-div2-div3-player-catalog-audit.md` | `35ea24256d23` | 未確認 |
| `docs/superpowers/reports/2026-11-15-div1-player-catalog-audit.md` | `163e92cd6335` | 未確認 |
| `docs/superpowers/reports/2026-11-15-div2-div3-player-catalog-audit.md` | `6170a224edc1` | 未確認 |
| `docs/superpowers/specs/2026-09-09-player-team-sync-design.md` | `225642969e04` | 未確認 |
| `docs/superpowers/specs/2026-10-03-multi-team-favorites-design.md` | `d27f95d09e72` | 未確認 |
| `docs/superpowers/specs/2026-10-10-player-history-search-design.md` | `01396873e18f` | 未確認 |
| `docs/superpowers/specs/2026-10-11-player-catalog-update-design.md` | `30979e863a82` | 未確認 |
| `docs/superpowers/specs/2026-11-01-ui-usability-design.md` | `ed19d49f8e7b` | 未確認 |
| `docs/superpowers/specs/2026-11-03-schedule-polish-design.md` | `8bd77173aadd` | 未確認 |
| `docs/superpowers/specs/2026-11-15-div1-player-catalog-audit-design.md` | `e47524c52c7d` | 未確認 |
| `docs/superpowers/specs/2026-11-15-div2-div3-player-catalog-audit-design.md` | `fb4ab61173bf` | 未確認 |

## Android/他Platform設定 (20)

| Path | SHA-256 (開始時) | Batch 09確認区分 |
|---|---|---|
| `Platforms/Android/AndroidManifest.xml` | `9496572b5161` | 全体確認（Batch 09） |
| `Platforms/Android/MainActivity.cs` | `36eb4a91585c` | 全体確認（Batch 09） |
| `Platforms/Android/MainApplication.cs` | `662b39dc3cc2` | 全体確認（Batch 09） |
| `Platforms/Android/Resources/values/colors.xml` | `4c8e8a8a848b` | 全体確認（Batch 09） |
| `Platforms/Android/Resources/xml/backup_rules.xml` | `4d6f2640d3b5` | 全体確認（Batch 09） |
| `Platforms/Android/Resources/xml/data_extraction_rules.xml` | `25cd789a95e0` | 全体確認（Batch 09） |
| `Platforms/MacCatalyst/AppDelegate.cs` | `4559e98da10a` | 未確認 |
| `Platforms/MacCatalyst/Entitlements.plist` | `9b71c83511e9` | 未確認 |
| `Platforms/MacCatalyst/Info.plist` | `8c406bb7ec74` | 未確認 |
| `Platforms/MacCatalyst/Program.cs` | `00adacc0ef9d` | 未確認 |
| `Platforms/Tizen/Main.cs` | `cc8d5116c829` | 未確認 |
| `Platforms/Tizen/tizen-manifest.xml` | `4517c1bc3319` | 未確認 |
| `Platforms/Windows/App.xaml` | `ff720b2778a7` | 未確認 |
| `Platforms/Windows/App.xaml.cs` | `d87b18fd4e0e` | 未確認 |
| `Platforms/Windows/Package.appxmanifest` | `c19bf82a9618` | 未確認 |
| `Platforms/Windows/app.manifest` | `a0d88eda7aa1` | 未確認 |
| `Platforms/iOS/AppDelegate.cs` | `4559e98da10a` | 未確認 |
| `Platforms/iOS/Info.plist` | `9d33635b8896` | 未確認 |
| `Platforms/iOS/Program.cs` | `00adacc0ef9d` | 未確認 |
| `Platforms/iOS/Resources/PrivacyInfo.xcprivacy` | `258efff2ce86` | 未確認 |

## データ・画像・資産 (105)

| Path | SHA-256 (開始時) | Batch 09確認区分 |
|---|---|---|
| `Resources/AppIcon/appicon.png` | `f3ba3ac9ffc6` | 未確認 |
| `Resources/Fonts/OpenSans-Regular.ttf` | `037236ed4bf5` | 未確認 |
| `Resources/Fonts/OpenSans-Semibold.ttf` | `5e8d9e1a8908` | 未確認 |
| `Resources/Images/Teams/chugoku_electric_power_red_reglions.png` | `4a25be7ef0ba` | 未確認 |
| `Resources/Images/Teams/green_rockets_tokatsu.png` | `fd88b8600fc8` | 未確認 |
| `Resources/Images/Teams/hanazono_kintetsu_liners.png` | `e5036b2f6b87` | 未確認 |
| `Resources/Images/Teams/hino_red_dolphins.png` | `0c1621b2510d` | 未確認 |
| `Resources/Images/Teams/jr_east_green_warriors_tokatsu_2026.png` | `7e28e60237f3` | 未確認 |
| `Resources/Images/Teams/kawagoe_sayama_secom_rugguts_2026.png` | `382857794cdf` | 未確認 |
| `Resources/Images/Teams/kobelco_kobe_steelers.png` | `bdac70286475` | 未確認 |
| `Resources/Images/Teams/kubota_spears_funabashi_tokyo_bay.png` | `4d25927b7127` | 未確認 |
| `Resources/Images/Teams/kurita_water_gush_akishima.png` | `b64b6f130c9d` | 未確認 |
| `Resources/Images/Teams/kyuden_voltex.png` | `e796c6e56e7c` | 未確認 |
| `Resources/Images/Teams/lelir_fukuoka.png` | `49af731635c8` | 未確認 |
| `Resources/Images/Teams/maruwa_momotaros_narita_2026.png` | `3531b0ff1cdb` | 未確認 |
| `Resources/Images/Teams/mazda_skyactivs_hiroshima_2026.png` | `22df5d963d1d` | 未確認 |
| `Resources/Images/Teams/mie_honda_heat.png` | `c562403565ee` | 未確認 |
| `Resources/Images/Teams/mitsubishi_sagamihara_dynaboars.png` | `23943a07203e` | 未確認 |
| `Resources/Images/Teams/nippon_steel_kamaishi_seawaves.png` | `73e36cab477e` | 未確認 |
| `Resources/Images/Teams/red_hurricanes_osaka.png` | `77e3654f6775` | 未確認 |
| `Resources/Images/Teams/ricoh_blackrams_tokyo.png` | `1bf3437ef5b0` | 未確認 |
| `Resources/Images/Teams/ricoh_blackrams_tokyo_2026.png` | `1bf3437ef5b0` | 未確認 |
| `Resources/Images/Teams/saitama_panasonic_wild_knights_2026.png` | `a8edc4f112c0` | 未確認 |
| `Resources/Images/Teams/saitama_wild_knights.png` | `a8edc4f112c0` | 未確認 |
| `Resources/Images/Teams/sayama_secom_rugguts.png` | `382857794cdf` | 未確認 |
| `Resources/Images/Teams/shimizu_koto_blue_sharks.png` | `39474526cc91` | 未確認 |
| `Resources/Images/Teams/shizuoka_blue_revs.png` | `974f9d2dba75` | 未確認 |
| `Resources/Images/Teams/skyactivs_hiroshima.png` | `22df5d963d1d` | 未確認 |
| `Resources/Images/Teams/tochigi_honda_heat_2026.png` | `5e6a5f2743e3` | 未確認 |
| `Resources/Images/Teams/tokyo_sungoliath.png` | `0d96e105dcf2` | 未確認 |
| `Resources/Images/Teams/tokyo_suntory_sungoliath_2026.png` | `f15764bf8fc8` | 未確認 |
| `Resources/Images/Teams/toshiba_brave_lupus_musashi_2026.png` | `3389337fcac4` | 未確認 |
| `Resources/Images/Teams/toshiba_brave_lupus_tokyo.png` | `3389337fcac4` | 未確認 |
| `Resources/Images/Teams/toyota_shuttles_aichi.png` | `f555986751d8` | 未確認 |
| `Resources/Images/Teams/toyota_verblitz.png` | `28af8ed7f66e` | 未確認 |
| `Resources/Images/Teams/urayasu_d_rocks.jpg` | `26609e685102` | 未確認 |
| `Resources/Images/Teams/yakult_levins_toda.png` | `fb8afbdd796e` | 未確認 |
| `Resources/Images/Teams/yokohama_canon_eagles.png` | `e875f4317993` | 未確認 |
| `Resources/Images/nav_calendar.svg` | `385a08813a63` | 未確認 |
| `Resources/Images/nav_home.svg` | `f276b4b10e4d` | 未確認 |
| `Resources/Images/nav_jersey.svg` | `26c7eaa4ffd2` | 未確認 |
| `Resources/Images/nav_more.svg` | `1397294a01cd` | 未確認 |
| `Resources/Images/nav_teams.svg` | `6ea7de924b80` | 未確認 |
| `Resources/Images/schedule_filter.svg` | `4aba723e4fbe` | 未確認 |
| `Resources/Raw/cache/teams/100/team_logo_7af6f1cfcb85.png` | `7af6f1cfcb85` | 未確認 |
| `Resources/Raw/cache/teams/101/team_logo_bdac70286475.png` | `bdac70286475` | 未確認 |
| `Resources/Raw/cache/teams/102/team_logo_a8edc4f112c0.png` | `a8edc4f112c0` | 未確認 |
| `Resources/Raw/cache/teams/103/team_logo_3389337fcac4.png` | `3389337fcac4` | 未確認 |
| `Resources/Raw/cache/teams/104/team_logo_28af8ed7f66e.png` | `28af8ed7f66e` | 未確認 |
| `Resources/Raw/cache/teams/105/team_logo_c562403565ee.png` | `c562403565ee` | 未確認 |
| `Resources/Raw/cache/teams/106/team_logo_23943a07203e.png` | `23943a07203e` | 未確認 |
| `Resources/Raw/cache/teams/107/team_logo_e875f4317993.png` | `e875f4317993` | 未確認 |
| `Resources/Raw/cache/teams/108/team_logo_1bf3437ef5b0.png` | `1bf3437ef5b0` | 未確認 |
| `Resources/Raw/cache/teams/109/team_logo_fd88b8600fc8.png` | `fd88b8600fc8` | 未確認 |
| `Resources/Raw/cache/teams/110/team_logo_e796c6e56e7c.png` | `e796c6e56e7c` | 未確認 |
| `Resources/Raw/cache/teams/111/team_logo_39474526cc91.png` | `39474526cc91` | 未確認 |
| `Resources/Raw/cache/teams/112/team_logo_f555986751d8.png` | `f555986751d8` | 未確認 |
| `Resources/Raw/cache/teams/113/team_logo_73e36cab477e.png` | `73e36cab477e` | 未確認 |
| `Resources/Raw/cache/teams/114/team_logo_e5036b2f6b87.png` | `e5036b2f6b87` | 未確認 |
| `Resources/Raw/cache/teams/115/team_logo_0c1621b2510d.png` | `0c1621b2510d` | 未確認 |
| `Resources/Raw/cache/teams/116/team_logo_77e3654f6775.png` | `77e3654f6775` | 未確認 |
| `Resources/Raw/cache/teams/117/team_logo_b64b6f130c9d.png` | `b64b6f130c9d` | 未確認 |
| `Resources/Raw/cache/teams/118/team_logo_382857794cdf.png` | `382857794cdf` | 未確認 |
| `Resources/Raw/cache/teams/119/team_logo_4a25be7ef0ba.png` | `4a25be7ef0ba` | 未確認 |
| `Resources/Raw/cache/teams/120/team_logo_22df5d963d1d.png` | `22df5d963d1d` | 未確認 |
| `Resources/Raw/cache/teams/121/team_logo_fb8afbdd796e.png` | `fb8afbdd796e` | 未確認 |
| `Resources/Raw/cache/teams/122/team_logo_49af731635c8.png` | `49af731635c8` | 未確認 |
| `Resources/Raw/cache/teams/97/team_logo_4d25927b7127.png` | `4d25927b7127` | 未確認 |
| `Resources/Raw/cache/teams/98/team_logo_974f9d2dba75.png` | `974f9d2dba75` | 未確認 |
| `Resources/Raw/cache/teams/99/team_logo_f15764bf8fc8.png` | `f15764bf8fc8` | 未確認 |
| `Resources/Raw/cache_manifest.txt` | `96fbcdb711d9` | 未確認 |
| `Resources/Raw/league-one-players-2026-27.json` | `4019dc71b2e9` | 未確認 |
| `Resources/Raw/leagueone_seed.db` | `1612e96d42a4` | 未確認 |
| `Resources/Raw/player-catalog-manifest.json` | `d6deb2e847ba` | 未確認 |
| `Resources/Splash/splash.png` | `0357233ec9b5` | 未確認 |
| `player-data/manifest.json` | `55fb94feb415` | 未確認 |
| `player-data/schema/manifest.schema.json` | `9214a23e076a` | 未確認 |
| `player-data/schema/shard.schema.json` | `d7a965d515ae` | 未確認 |
| `player-data/snapshots/2026-27/teams/123/c9c50f043209ed4c0db9f2de4b2199fa5545650819f2f5b5de1b52777611d581.json` | `c9c50f043209` | 未確認 |
| `player-data/snapshots/2026-27/teams/124/2dfbd0605f3737a3908735833db1002f7b3d46eb7a59228445c1c59af8d7d207.json` | `2dfbd0605f37` | 未確認 |
| `player-data/snapshots/2026-27/teams/125/3df9654bd84ed986cb8860bfdb9f994e1153b93718d9437b652f9e4fea6b38fc.json` | `3df9654bd84e` | 未確認 |
| `player-data/snapshots/2026-27/teams/126/7b8750d67ca5795076212934f90de057b5ecf7a1f87d531b56e377acc9434db1.json` | `7b8750d67ca5` | 未確認 |
| `player-data/snapshots/2026-27/teams/127/cf12f9a6f743213f26616bc4359c9fe8d33f072d291c96fc23610421b314de0a.json` | `cf12f9a6f743` | 未確認 |
| `player-data/snapshots/2026-27/teams/128/752c0695e80b26cce23b6b9cb6c28445a0553c8ad2969f3614a0e764b77e65cb.json` | `752c0695e80b` | 未確認 |
| `player-data/snapshots/2026-27/teams/129/950fdf96ccd690136ed31ce0d98e654e7a0b67cac723f72f3f397b46292f7a40.json` | `950fdf96ccd6` | 未確認 |
| `player-data/snapshots/2026-27/teams/130/138ebd05a96cebc84b531c816abd39552d40f86a92de92a083f56a0ca4d5ed0c.json` | `138ebd05a96c` | 未確認 |
| `player-data/snapshots/2026-27/teams/131/2256a0af052d91ce734aa247e61175aa0d9f54d1592f0dd602902abe8157c40c.json` | `2256a0af052d` | 未確認 |
| `player-data/snapshots/2026-27/teams/132/6bbce9437f4deef78fd3ce20f6bc8572444e54433c1e2d903650167ecb836eca.json` | `6bbce9437f4d` | 未確認 |
| `player-data/snapshots/2026-27/teams/133/4a8795584c9d6d010eb1a83f6c1a8adebf1bff5079dc8664d7a8ff9143890485.json` | `4a8795584c9d` | 未確認 |
| `player-data/snapshots/2026-27/teams/134/181b7951f9f1e81a281e087d72b57c210774bb41902aaecd3caa89b888191bd3.json` | `181b7951f9f1` | 未確認 |
| `player-data/snapshots/2026-27/teams/135/2434e5e04e9c1b551e349efd973a55cd1c75c8706ac2e9b33a5035b6a85ad472.json` | `2434e5e04e9c` | 未確認 |
| `player-data/snapshots/2026-27/teams/136/a8c47e6091f4925b198196616ffcd39535fd36c41d31840c2e1d5bd79f39b833.json` | `a8c47e6091f4` | 未確認 |
| `player-data/snapshots/2026-27/teams/137/a8e4b93e74a5b09cf1394468efe2af564e069b11d8a5a79ed29cbcb34ac1f04a.json` | `a8e4b93e74a5` | 未確認 |
| `player-data/snapshots/2026-27/teams/138/8584c01353ea7ae89295584d2ea81621fb7f1792841e0bdae0129801f1566b0f.json` | `8584c01353ea` | 未確認 |
| `player-data/snapshots/2026-27/teams/139/b4976e0eab0b2585be17a0f580d69ead3f7d686d638d977ab3997873bd4ea729.json` | `b4976e0eab0b` | 未確認 |
| `player-data/snapshots/2026-27/teams/140/c200b92a0e3256dedf058c661a9dbfda20bb67196ea55253eff0341e8c430f1d.json` | `c200b92a0e32` | 未確認 |
| `player-data/snapshots/2026-27/teams/141/45c7dae08ea237fa7a49114691b936b04712af812af6bce75d6d6dd9b749534a.json` | `45c7dae08ea2` | 未確認 |
| `player-data/snapshots/2026-27/teams/142/0e2e096161cb0a5ef6f43ec6d0f2d1ba2658032b851d81860ada7d39af093d5e.json` | `0e2e096161cb` | 未確認 |
| `player-data/snapshots/2026-27/teams/143/369aafde3a4d36b4c87cb2b1f362c49fdcadc25c64f352057b2e95703d124537.json` | `369aafde3a4d` | 未確認 |
| `player-data/snapshots/2026-27/teams/144/c185e09110ee168ed698d9ac1bb4de2f2434624280fa7c9fa367d7ba423bfb1a.json` | `c185e09110ee` | 未確認 |
| `player-data/snapshots/2026-27/teams/145/0a4d1120942abf901e8e8faf8f800398ee2fa3def8d2f0a7e30395f8f3187182.json` | `0a4d1120942a` | 未確認 |
| `player-data/snapshots/2026-27/teams/146/a6dad316df1bca5c9d0bf4d9ee0d17f6bde9e21220f717c7156b7cfc6e6605ef.json` | `a6dad316df1b` | 未確認 |
| `player-data/snapshots/2026-27/teams/147/b4dec1b2eacf91ea12741bcce895301fb82f5fba83edc499d3fac930d5599bdd.json` | `b4dec1b2eacf` | 未確認 |
| `player-data/snapshots/2026-27/teams/148/fe1dd2ef2e99da89f65c37bf2ed517af199f563b1987411d1cb9a15dc6946b14.json` | `fe1dd2ef2e99` | 未確認 |
| `player-data/snapshots/2026-27/teams/149/abed3e88a28b4d6fb940f9ed3d4e168465fab4f2122f4596b92542bf699c75f9.json` | `abed3e88a28b` | 未確認 |

## テスト (37)

| Path | SHA-256 (開始時) | Batch 09確認区分 |
|---|---|---|
| `tests/OneRugbyNavi2.Core.Tests/AppInfoCopyTests.cs` | `fb3e8cf07f36` | 未確認 |
| `tests/OneRugbyNavi2.Core.Tests/AttendancePlanFixtureMatcherTests.cs` | `34dfb0710298` | 未確認 |
| `tests/OneRugbyNavi2.Core.Tests/BottomNavigationRouteTests.cs` | `52b77035efea` | 未確認 |
| `tests/OneRugbyNavi2.Core.Tests/DivisionSwipeGestureTests.cs` | `68858374de2c` | 未確認 |
| `tests/OneRugbyNavi2.Core.Tests/DivisionSwipeNavigationTests.cs` | `769b0a3ceb11` | 未確認 |
| `tests/OneRugbyNavi2.Core.Tests/FavoriteTeamLogicTests.cs` | `e6cf15e1abdf` | 未確認 |
| `tests/OneRugbyNavi2.Core.Tests/ImageBoundsValidatorTests.cs` | `e4ab0be0b18d` | 未確認 |
| `tests/OneRugbyNavi2.Core.Tests/ImageSignatureTests.cs` | `609debca0852` | 未確認 |
| `tests/OneRugbyNavi2.Core.Tests/MatchDataIntegrityTests.cs` | `e0194b8853bd` | 未確認 |
| `tests/OneRugbyNavi2.Core.Tests/MatchInProgressTests.cs` | `e5dc51fcd36c` | 未確認 |
| `tests/OneRugbyNavi2.Core.Tests/MatchJstTests.cs` | `389e63edf0b8` | 未確認 |
| `tests/OneRugbyNavi2.Core.Tests/MatchScoreDisplayTests.cs` | `91c6ffadf371` | 未確認 |
| `tests/OneRugbyNavi2.Core.Tests/OfficialRankingUrlTests.cs` | `1160ee7c4092` | 未確認 |
| `tests/OneRugbyNavi2.Core.Tests/OneRugbyNavi2.Core.Tests.csproj` | `a76084b99213` | 全体確認（Batch 09） |
| `tests/OneRugbyNavi2.Core.Tests/PlayerCatalogDistributionTests.cs` | `935e15fed266` | 部分確認（未読範囲あり） |
| `tests/OneRugbyNavi2.Core.Tests/PlayerCatalogTests.cs` | `e9a1e3eee4a3` | 未確認 |
| `tests/OneRugbyNavi2.Core.Tests/PlayerCatalogUpdateTests.cs` | `924e1835ccd7` | 未確認 |
| `tests/OneRugbyNavi2.Core.Tests/PlayerRegistrationCategoryLogicTests.cs` | `06dd62b5d849` | 未確認 |
| `tests/OneRugbyNavi2.Core.Tests/ScheduleAcrossDivisionsTests.cs` | `390f18b41427` | 未確認 |
| `tests/OneRugbyNavi2.Core.Tests/ScheduleCacheStoreTests.cs` | `69db3d581bfc` | 未確認 |
| `tests/OneRugbyNavi2.Core.Tests/ScheduleDisplayOrderTests.cs` | `a8dea42a3bb0` | 未確認 |
| `tests/OneRugbyNavi2.Core.Tests/ScheduleParserTests.cs` | `4323a8fa247a` | 部分確認（未読範囲あり） |
| `tests/OneRugbyNavi2.Core.Tests/ScheduleSameDayOrderTests.cs` | `242268b53e5d` | 未確認 |
| `tests/OneRugbyNavi2.Core.Tests/ScheduleSemanticsTests.cs` | `2cc6ea3022c0` | 未確認 |
| `tests/OneRugbyNavi2.Core.Tests/ScheduleSqliteRepositoryTests.cs` | `592f25ea4c00` | 部分確認（未読範囲あり） |
| `tests/OneRugbyNavi2.Core.Tests/SeasonAndCatalogParserTests.cs` | `a50929189224` | 未確認 |
| `tests/OneRugbyNavi2.Core.Tests/SecondaryNavigationMenuTests.cs` | `81267aa09c7f` | 未確認 |
| `tests/OneRugbyNavi2.Core.Tests/SqliteProviderCompatibilityTests.cs` | `a76cbedb2ff4` | 未確認 |
| `tests/OneRugbyNavi2.Core.Tests/TeamCatalogFetcherConcurrencyTests.cs` | `333218808e13` | 部分確認（未読範囲あり） |
| `tests/OneRugbyNavi2.Core.Tests/TeamClubPageLinkTests.cs` | `d03b0dacbe57` | 未確認 |
| `tests/OneRugbyNavi2.Core.Tests/TeamIndexParserTests.cs` | `6576e57fdaaf` | 未確認 |
| `tests/OneRugbyNavi2.Core.Tests/TeamLogoResolverTests.cs` | `0bc93e5ca880` | 未確認 |
| `tests/OneRugbyNavi2.Core.Tests/TeamOfficialPageLinkTests.cs` | `9962e6877819` | 部分確認（未読範囲あり） |
| `tests/OneRugbyNavi2.Core.Tests/TestImageAssetCache.cs` | `aaa9af56e284` | 未確認 |
| `tests/test_deduplicate_player_catalog.py` | `eb42d0f0bfb9` | 未確認 |
| `tests/test_normalize_player_history.py` | `d9e411fa50b0` | 未確認 |
| `tests/test_player_data_v2.py` | `18ec1252bf05` | 全体確認（Batch 09） |

## Python・shell保守ツール (18)

| Path | SHA-256 (開始時) | Batch 09確認区分 |
|---|---|---|
| `tools/audit_player_catalog_accuracy.py` | `414a0992b4a5` | 未確認 |
| `tools/audit_shizuoka_roster.py` | `b9aea1e087cb` | 未確認 |
| `tools/cloud/README.md` | `ef57fbb0bb5f` | 未確認 |
| `tools/cloud/doctor-maui11.sh` | `6b7b49ff472c` | 未確認 |
| `tools/cloud/doctor.sh` | `3f5b082dd60f` | 未確認 |
| `tools/cloud/env-maui11.sh` | `49f23c6f9adc` | 部分確認（未読範囲あり） |
| `tools/cloud/env.sh` | `66b4749186c5` | 未確認 |
| `tools/cloud/setup-maui11.sh` | `1ff9d9f9cd9c` | 未確認 |
| `tools/cloud/setup.sh` | `ce86f1355bd0` | 未確認 |
| `tools/deduplicate_player_catalog.py` | `0c45dda7111f` | 未確認 |
| `tools/enrich_player_history_rugbydb.py` | `3d16a3d77e77` | 未確認 |
| `tools/migrate_player_catalog_v2.py` | `8b5a5e9c663c` | 未確認 |
| `tools/normalize_player_history.py` | `436a03fee016` | 未確認 |
| `tools/normalize_player_portraits.py` | `8f7cbb5651ea` | 未確認 |
| `tools/player_data_v2.py` | `516f70699e1d` | 全体確認（Batch 09） |
| `tools/update_player_data_v2.py` | `1d512f351106` | 未確認 |
| `tools/validate_player_catalog.py` | `db9b290977f8` | 未確認 |
| `tools/validate_player_data_v2.py` | `95a3834727b2` | 全体確認（Batch 09） |

## Batch 09で新規追加したレビュー対象（開始時tracked 304件には含まない）

| Path | 確認区分 |
|---|---|
| `Core/OneRugbyNavi2.Core/ExternalWebLink.cs` | 全体確認・テスト済み |
| `Core/OneRugbyNavi2.Core/TeamLogoSourceUrl.cs` | 全体確認・テスト済み |
| `Infrastructure/OneRugbyNavi2.Infrastructure/BoundedHttpContent.cs` | 全体確認・テスト済み |
| `tests/OneRugbyNavi2.Core.Tests/AndroidBackupPrivacyTests.cs` | 全体確認・テスト済み |
| `tests/OneRugbyNavi2.Core.Tests/BoundedHttpContentTests.cs` | 全体確認・テスト済み |
| `tests/OneRugbyNavi2.Core.Tests/ExternalWebLinkTests.cs` | 全体確認・テスト済み |
| `tests/OneRugbyNavi2.Core.Tests/TeamLogoSourceUrlTests.cs` | 全体確認・テスト済み |
| `tools/cloud/coverage-maui11.sh` | 全体確認・実行済み |

集計: 上記ベースラインの各行の区分はテーブルを機械集計すること。仕様/開発文書、データ/画像資産の行はコード確認数に含めず、今回レビューした個別資料はBatch09報告に別記する。資産の全数権利確認は未実施。

## Batch 09で新規追加したファイル（開始時tracked母数の外）

| Path | Batch 09確認区分 |
|---|---|
| `Core/OneRugbyNavi2.Core/ExternalWebLink.cs` | 全体確認（Batch 09） |
| `Core/OneRugbyNavi2.Core/TeamLogoSourceUrl.cs` | 全体確認（Batch 09） |
| `Infrastructure/OneRugbyNavi2.Infrastructure/BoundedHttpContent.cs` | 全体確認（Batch 09） |
| `tests/OneRugbyNavi2.Core.Tests/AndroidBackupPrivacyTests.cs` | 全体確認（Batch 09） |
| `tests/OneRugbyNavi2.Core.Tests/BoundedHttpContentTests.cs` | 全体確認（Batch 09） |
| `tests/OneRugbyNavi2.Core.Tests/CacheSizeLimitTests.cs` | 全体確認（Batch 09） |
| `tests/OneRugbyNavi2.Core.Tests/ExternalWebLinkTests.cs` | 全体確認（Batch 09） |
| `tests/OneRugbyNavi2.Core.Tests/TeamLogoSourceUrlTests.cs` | 全体確認（Batch 09） |
| `tools/cloud/coverage-maui11.sh` | 全体確認（Batch 09） |

## Batch 10 レビュー追記

基準ツリー: Batch 10開始SHA `ebad0e6b65274896a19e497ef55e45277974e2a4`。対象本文はGit blob SHAで識別し、詳細な確認状態は[`batch-10-review-ledger.md`](batch-10-review-ledger.md)を参照。Batch 09で部分確認だった製品コード24件はすべて本文を再確認し、レビュー完了。別枠「その他設定」4件も本文を確認。従来の89件（部分確認30件+未確認59件）と別枠「その他設定」4件（部分確認1件+未確認3件）を合わせて93件。未完了区分の内訳は製品コード24件、既存テスト35件（5部分+30未確認）、Python/shellツール16件（1部分+15未確認）、他OS platform設定14件、その他設定4件。製品コード24件、テスト35件、ツール16件、他OS設定14件、その他設定4件の本文を確認し、2件の修正テストも追加レビューした。従って93件の残存レビューを完了。

仕様文書は42件あり、全件逐条確認はしていない。コード/テスト/設定/スクリプトのレビュー完了と、仕様書全体の一括レビュー完了は区別する。過去のBatch別状態は履歴として維持する。

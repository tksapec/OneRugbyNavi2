# Batch 20 coverage and test results

Measured after C18–C21 implementation and independent review on the final product/test source state.

| Scope | Line coverage | Branch coverage |
|---|---:|---:|
| Core + Infrastructure | 85.4% | 70.1% |
| Core | 93.0% | 77.7% |
| Infrastructure | 80.7% | 63.5% |

`ONERUGBY_PLAYER_DATA_CANDIDATE_MANIFEST=/tmp/onerugby-b20-candidate.lMsBG2/player-data/manifest.json bash tools/cloud/coverage-maui11.sh /tmp/onerugby-batch20-coverage.xml` ran the complete C# suite, including the revision 11 candidate integration test: **464 passed, 0 failed, 0 skipped**. The C18 matcher/repository regression tests, C19 hash-consistent malformed-cache fallback cases, C20 page state tests, and C21 two-generation capacity test are included.

The Python suite completed **29 passed, 0 failed**. The revision 11 v2 release validator accepted season `2026-27`, revision 11, 1,451 players, 27 teams, and 27 shards. The legacy v1 catalog validator returned **2 existing data errors** (Hunter Paisami and Grant Williams representative-history sources), 0 warnings; no player data was changed.

`dotnet format analyzers` for app and Core.Tests succeeded. NuGet vulnerability scans for app, Core, Infrastructure, and Core.Tests reported no vulnerable packages. MSBuild server startup timed out for some parallel package queries; each query completed successfully using the in-process fallback.

The first C# coverage report is `/tmp/onerugby-batch20-coverage.xml`. After the final review fixes and test rename, the coverage run was repeated to `/tmp/onerugby-batch20-coverage-final.xml`: **464/0/0**, same percentages. The report is not committed. Aggregate SHA-256 of the sorted changed C# product/test source paths and file bytes at this final test run: `0f84fff2986ea37c49d426cdd5412172a063e70932e13aecd7674785e5376f09` (10 changed/new `.cs` files; each UTF-8 relative path, NUL, file bytes, NUL fed in sorted order). Coverage percentages are descriptive and were not a target for extra tests beyond C18–C21.

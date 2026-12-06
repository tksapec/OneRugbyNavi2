# Local 13 実施記録

実施日: 2026-12-06 (JST)

## 対象・結論

- 指示: `codex-instructions` の `docs/codex/local-13.md`、指示branch SHA `bb49fc0f941a5a2ae06f23ba46773207e4d08c65`。
- 作業: `codex-work/local-13`。開始SHA `5d819c9e589648bc5de10b6b8dabbc6e28c4a7e9`。
- 目的: Local12後日のユーザー受入報告の追補、現行仕様、main統合候補/Release readiness、APK管理、選手データ更新手順の文書化。
- 結果: 受入報告はユーザー報告として記録し、過去のCodex直接観測不可と区別した。A01〜A15とU03/U05/U06/U07の状態を累積表へ整理。current-specificationとplayer-data-maintenanceを現状に更新し、統合準備資料を作成した。

今回の変更は資料のみ。製品/test/config/依存/SDK/DB/識別キー/version/署名/permission/選手データ/manifest/URL/image資産、APKを変更していない。全テスト、build、install、端末操作も再実行していない。検証は既存evidenceとremoteをread-onlyで照合し、資料差分のwhitespace/privacy/path確認を行った。

## Local12手動報告

Local13指示書に転記されたユーザー後日報告は、Local12最終APK `e48960fdf0939518f822d1f663cd23edba3957a935668bfd58c28e6b7c839146` に対する5項目合格である。対象はMore復帰、Ranking/Infoからの復帰、戻る操作、通常の選手データ更新、既存観戦予定/favoriteの維持。報告には不合格申告はない。

実施route、反復数、更新後のrevision/件数/絞込結果、個別状態の詳細は報告されていない。既存Local12記録にあるUI取得不能は当時のCodex観測として保持し、その後のユーザー報告を別の証拠区分で追記した。U06の保持detail表示、A01〜A15全件、全画面・team logo表示を合格扱いしていない。詳細は[Local 13受入追補](local-13-acceptance.md)。

## 統合候補の現況

- remote mainは`ef71554180084bbbecc5575c14581e7a434b8f1c`で、依頼時に指定された基準から変化なし。
- Local12製品候補は`5d819c9e589648bc5de10b6b8dabbc6e28c4a7e9`。mainはこの候補のancestorで、merge-baseはmain。Local12時点の比較はmainから78 commits ahead / 0 behind、299 files、+22,270 / -1,991 lines。
- GitHub metadataでrepository visibilityはpublic。workflowはmain/candidate treeとも0件、Actionsは実行していない。main branch-protection APIはintegration accessの403となり、保護規則の有無・必須check・merge権限を確認できていない。
- Local12履歴と今回の資料上のprivacy checkで、APK/AAB、user DB sidecar、log/screenshotの追跡は0件、対象secret/identifier pattern matchも0件だった。意図された`Resources/Raw/leagueone_seed.db`は製品seed asset。過去公開履歴に識別情報が残る可能性はLocal10/11記録で未解決のまま言及されている。今回の通常commitは過去履歴を匿名化・削除しない。

この作業ではmain merge/push、PR、release、正式署名、player-data公開、Actions起動をしていない。比較値、履歴/risk、future fast-forward案は[Local 13 release readiness](release-readiness-local-13.md)に記録した。

## Local12 APKの読み取り確認

Local12専用worktreeに既存のversioned Release APK `bin/Release/net11.0-android/OneRugbyNavi2-v1.0.0.apk` があり、32,625,066 bytes、SHA-256 `e48960fdf0939518f822d1f663cd23edba3957a935668bfd58c28e6b7c839146`。package `com.tksapec.onerugbynavi2` / version 1.0.0 / code 10000、min API 24、target/compile API 37、arm64-v8a/x86_64、Android debug signer fingerprint `9a1d8803e3cbb684d32692f2a246a9f8d63f17350855c405e63f56c736bfe8bc`。

APK署名のread-only検証に成功。Local12記録のpackage/API/ABI/permissions/backup rules/LICENSES/assembly-store確認と、user0 installed base hash一致を参照する。最終製品ソースを含むcommit `36d2b6069dc82ceadf6b29f069aae2ca85e63cb9` からLocal12 branch HEADまではdocsのみの差分で、APK入力の製品treeは変わっていない。Local13ではAPKを再生成・コピー・移動せず、Gitへ追加していない。したがって同じLocal12 APKは同じ製品code tree向けの検証artifactとして再利用可能だが、正式配布物ではない。[APK管理詳細](release-readiness-local-13.md)。

## 選手配信・資料

2026-12-06に`player-data` remote HEAD `e8af3cf1eff1c8ce66538f4b62bcbbac655eed56`と公開raw manifestの読戻しを確認。公開revision 11、2026-27、1,451 players、27 teams/27 shards、3,289,186 referenced bytes、manifest SHA-256 `3921d57e6bf2936278e983bd9a976c7e7253b4de8d249809b11a39b1d1f2ec87`。これはLocal12 user testの画面値ではなく、公開配信metadataの独立読取値。

今後のrevision 12+更新は現行`player-data` snapshotをsourceとして、公式根拠、未確認/競合保持、immutable shard、単調増加revision、validator/review、expected-SHA compare-and-update、公開後raw GET検証を行う。[更新手順](../player-data-maintenance.md)。今回データを変更・公開していない。

## 作業・検証の区分

Local12のC# 551 / Python 29 / analyzer / 4-project vulnerability check / Debug・Release / APK検証は当該記録から引き継いだ既往結果であり、Local13では再実行していない。Local13で実施した確認はbranch graph/ref、public manifest/read URL、既存APK file/hash/signature、Git追跡対象と限定pattern、文書差分である。

実効configは`gpt-6-luna`、reasoning `low`、service tier `default`。独立製品code reviewerやサブエージェントは用いていない。資料差分は独立の資料レビューではなく、指示/証拠との対照と最終差分チェックを実施する。

commit/push後のLocal13 SHA、remote ref一致、clean worktreeは完了報告に記載する。main、Local01〜12、instruction、candidate source、正式配信branchは変更しない。

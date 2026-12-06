# 統合Batch 13 実施記録

- 指示書: `codex-instructions` / `docs/codex/batch-13.md`, SHA `08e6c2db96eecc7673e17af9d039371e65c2a03d`。参照専用で作業ブランチへmergeしていない。
- 開始: `codex-work/batch-12` / `35bab564116261b79a133d85e59097deb9a3f791`、status clean。作業: `codex-work/batch-13`。mainとplayer-data branchは変更しない。
- SDK/runtime: .NET SDK 11.0.100、Android API 37、min API 24を維持。候補revision 11 SHA `55949e0b6ac47d35fecfc2286908eed0f1d4d57c`は検証入力のみで、製品bundle/正式配信データへ書き戻していない。

## 実施

- 同じCloudでBatch12開始SHAのbaselineを再測定し、同じSDK/Release/fixture/測定ハーネスで変更後を測定。v2の処理時間・allocation、HTTP要求/bytes、shard JSON parse count/bytes、shard stage allocation/time、budget envelope reads/bytesを保存。原因と改善前後は[`performance-batch-13.md`](performance-batch-13.md)、計測値はbaseline/final JSON/CSVを参照。
- `PlayerCatalogParser.TryValidate`を追加し、DistributionServiceが構築済みcatalogを直接検査できるようにした。これにより生成JSONを直ちに再parseする処理を除去。Cache envelopeはUTF-8 byte arrayへ直接serializeし、原子的保存でUTF-16中間文字列と再エンコードを除いた。`List<PlayerRecord>`はmanifest件数でcapacityを確保。SHA、revision/ID/category/source/size、active/previous保護、原子的切替、全shard検証は維持。
- 異常系回帰: 呼出側が戻り値のmutable source listを変更後、次revisionがローカル変更を引き継がず、remote shardから復元するテストを追加。既存のrollback、tampered shard、oversized cache、active generation保持テストを含めて再実行。
- C# coverage/異常系: [`coverage-batch-13.md`](coverage-batch-13.md)。APK/SBOM/ライセンス: [`apk-artifact-license-batch-13.md`](apk-artifact-license-batch-13.md), [`apk-artifact-sbom-batch-13.csv`](apk-artifact-sbom-batch-13.csv)。Cloud完了判定と将来の実機受入れ案は[`cloud-completion-assessment.md`](cloud-completion-assessment.md), [`local-codex-handover.md`](local-codex-handover.md)。

## 検証結果

- Python: 26 tests + 7 subtests passed。revision11 Python validator: 2026-27 / revision11 / 1,451 players / 27 teams / 27 shards valid、unresolved data review 0。
- C#: 409 passed / 0 failed / 0 skipped。Core/Infrastructure line/branch coverage 93.0/78.1% / 78.4/61.4%; aggregate 84.3/69.5%。Infra branch目安70%未達。
- Android Debug build: success、warnings 0/errors 0。Release publishでsigned APKを生成し、application ID/min API/target API/ABI/permissions/APK SHA-256/size、APK signatureを確認。final APKは32,588,202 bytes / `ae4e519b2b930cad8da94be60da995988864414f60d90a17254a9b94e08178cd`。Cloud Debug certificateのため配布用成果物ではない。
- NuGet direct/transitive vulnerability query: 3 projectでvulnerable packageなし。`git diff --check`/staged checkは最終commit前後に記録。
- APK静的検査: ID `com.tksapec.onerugbynavi2`、min API24、target API37、arm64-v8a/x86_64。`apksigner verify` v2/v3 success。権限はINTERNET、ACCESS_NETWORK_STATEとアプリ固有dynamic receiver permission。

## 未完了と制約

- one-shard/oversized allocationの30%削減目標は未達。今回の同環境再測定では両ケースとも約7%減。initialは141,871,630 bytesでBatch11目安148,231,395以下だが今回直前baselineより5.9%増、no-changeは割当ほぼ同じ。Cloud CPU変動が大きく時間改善は確定できない。全shard parse/envelope load・validationが残る。
- Infrastructure branch coverageは61.4%。root環境のdelete-denied、実機のネットワーク/ライフサイクルUI検証を実施できない。
- APK assembly store内個別assembly、DEX class attribution、runtime native残り6件は厳密なartifact mapping未確立。画像/チームロゴ権利と正式署名・配布判断はユーザー/権利者の確認が必要。
- Android Emulator/Appium、`/dev/kvm`、接続device、`dotnet-trace`なし。実機確認は引継ぎ案のみで、ローカルCodex移行は開始していない。
- ユーザー希望のGPT-6 Luna/軽を選択・実測できるモデル設定表示はなく、モデル名/推論強度を確認できない。利用量も取得できない。

## Git・公開境界

作業差分は本ブランチのみcommit/push対象。main、`player-data-review/2026-12-02`、`codex-instructions`、製品player dataを変更せず、GitHub Actions/PR/releaseを実行しない。commit SHAとpush先remote SHA、clean statusは最終作業後に本節へ追記する。

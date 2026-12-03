# OneRugbyNavi2 ローカル検証01 — Cloud完了後の環境確認・実機受入準備

2026-12-03（改訂2。旧 local-01.md は履歴として保持し、今回の指示書を優先する）
Cloud完了基準: codex-work/batch-17 / 6daf044a439bb0de7ba98b09372bed34c3d02e0d
製品・テストソース検証SHA: fe69c3fc90e510a39152ef7bc4becf4c113e59a7
保存: codex-work/local-01
main基準: ef71554180084bbbecc5575c14581e7a434b8f1c
選手データ候補（読取専用）: 55949e0b6ac47d35fecfc2286908eed0f1d4d57c (revision 11)

## 0. 方針
ChatGPTはBatch17のR01〜R08の修正・独立再レビューを完了し、Cloud作業の終了を承認した。次はローカルCodexによる検証工程。今回の範囲はPC・SDK・Android環境・対象端末の確認、ローカルでのクリーンbuild、実機受入計画と安全な試験準備に限定する。Cloudで完了した全体レビュー、性能/coverage数値追求、完全SBOM調査、UI全面変更は繰り返さない。main統合、正式配布、選手データ正式反映は別承認。
開始時にAGENTS.md、ユーザー指示、実際の作業ディレクトリ、git status/branch/HEAD/remotes、未コミット・未追跡の変更を確認。既存作業の破棄、reset --hard、git clean、強制checkout/force pushは禁止。既存worktreeの状態に問題がある場合は隔離worktreeを検討し、変更を勝手に退避・上書きしない。指示書branchは参照のみ。
docs/phase0/batch-15.md、batch-16.md、batch-17.md、coverage-batch-17.md、apk-artifact-license-batch-17.md、cloud-completion-assessment.md、local-codex-handover.md、current-specification.md、tools/cloud/README.md、global.jsonを確認。Cloud用Linux shell手順をWindows等のローカル環境へそのまま適用しない。
原則GPT-6 Luna・軽。必要時のみ同一モデル内で推論強度を上げる。上位モデルへの変更は明示許可、GPT-6.1 Terraを超えるモデルはユーザー明示指定時のみ。実際に選択したモデル/推論強度が確認できない場合は明記。サブエージェント原則なし。利用量を抑制し品質に必要な検証は省略しない。

## A. ローカル環境調査
OS、CPU/architecture、空き容量、Git、.NET SDK 11.0.100、workload set 11.0.100.1/maui-android 11.0.0、MAUI package、JDK17、Android API37/Build Tools37.0.0、ADB/apksigner/apkanalyzer、Android Emulator/仮想化環境の有無とバージョンを確認。Cloud固定環境と差を記録。既存SDK、IDE、JDK、Android SDK、環境変数、証明書を無断上書きしない。必要な導入/更新がある場合、公式の方法・固定バージョン・影響範囲を示し、システム設定変更・追加インストール・ライセンス受諾はユーザー承認後。既存環境から可能な検証を進める。SDKが不足する場合に代替TFMへ勝手に変更しない。パス/端末識別情報は必要な範囲だけ報告し、認証情報・秘密鍵・個人情報を取得/記録/commitしない。

## B. 最終ソースのローカルbuild
Cloud完了SHA 6daf044a439bb0de7ba98b09372bed34c3d02e0dを起点とする。検証済み製品/テストソースがBatch17検証時SHA fe69c3fc90e510a39152ef7bc4becf4c113e59a7と同じことをdiffで確認。隔離clean worktree等で旧bin/obj/publishの流用を防止。環境が揃えばrestore、C#全suite（可能ならrevision11候補を検証専用の一時パスで指定）、Python全suite、Debug build、Release publishを実施。Cloudとの差異と失敗原因を記録。全suiteとcoverageの重複実行や性能ハーネス再実行は不要。候補を入手できない場合は候補依存テストの状態を明記し成功扱いしない。候補を製品へコピーしない。
新APKの生成経路・対象ソース・Infrastructure DLL・assembly storeへの反映を必要範囲で確認。Batch17 Cloud APKのSHA-256 9c1b44c90214aeed11df017310b568506011fda1243b4c86f4f3ab312dd829d0、32,592,298 bytesは参考。ローカル署名やツール差によりhashが異なる可能性があり、同一hashを合格条件にしない。実際の新成果物のhash/size/ID/version/API/ABI/permissions/署名/NOTICEを記録。Batch16/17の初回publishの無診断exit1と旧publish artifact誤参照を踏まえ、Releaseはsingle-node（MSBuild /m:1）と詳細ログを基本とし、失敗時は詳細ログと出力先を確認。並列失敗の根因は未特定であり、解決済みと断定しない。古いAPKを成功成果物にしない。
application ID com.tksapec.onerugbynavi2、version 1.0.0/10000、min API24、target API37、arm64-v8a/x86_64、既存データ互換性・配信URL・権限・backup除外を維持。検証用署名のみ。正式署名鍵の探索/利用/生成、versionCode増加、配布は今回行わない。製品コード変更は禁止（別途承認が必要）。環境差に起因する失敗は調査し、修正が必要なら提案して報告。既存機能の変更や不具合修正の範囲拡大は独断で行わない。

## B-2. Batch17独立再レビューの補足検証
Cloud基準C#431件成功/失敗0/skip0、Python26件成功、revision11 Python/C# validator成功、Core93.0/78.1%、Infrastructure79.8/62.7%、合算84.9/70.0%（line/branch）。検証時SHAから最終SHAまでの変更はMarkdown5件のみであることを再確認する。
以下はChatGPT再レビューで特定した追加確認事項。新規重大不具合と確定したものではない。環境が揃えば隔離fixtureで限定確認し、証拠を残す。必要に応じテストコードを追加してよいが、製品コードの修正・依存変更は本工程では許可しない。再現した不具合は原因と影響、最小修正案を報告して停止する。難しい場合は次工程へ引継ぐ。
- R02: active/previous双方が存在する状態で32MiB超のenvelope activationを拒否し、両ファイルとmarkerが変更されず、旧世代が読めることと次の正常更新を確認。既存テストはprevious不存在の場合を対象としている。境界検証の共通処理を再利用。
- R04: 既存テストは書込み前のcancel済みtokenを対象とする。SQLite transaction途中のcancel/rollback、最新snapshot・観戦予定保持について、決定的かつ既存設計を壊さない再現方法を調べ、可能なら確認。UI側は実機工程でシーズン連続切替、同一season連続refresh、遅延/失敗/取消の競合を検証する。既にcommit済みの結果はrollback済みと扱わない。
- R07: backupの時系列選択がLastWriteTimeUtcに依存しているため、コピー/復元によるmtimeの同値・逆転が起きた場合に保持2世代と復元候補選択が意図どおりか、隔離fixtureで確認する。正常backupを失うリスクを評価し、実データは使わない。既存の無効backupを残す仕様と失敗時に削除しない仕様を維持する。
- R01/R05/R06の実機残件を受入計画に追加：ロゴの検証済みcache/同梱/badge、通信失敗・不正/過大画像で直接URL取得が起きないこと、選手検索中の離脱復帰、DB schema/versionと実端末WAL/active reader/復旧。
- 現行DB構成はleagueone.db（参照用seed由来）とschedule-user-v1.db（日程cache/観戦予定が同じファイルの別テーブル）。後者全体の削除・復元は観戦予定に影響する。実機の安全計画をこの構成に合わせる。

## C. 端末と試験準備（実機データ保護最優先）
ユーザーが用意した検証端末/Emulatorの利用可否を確認。ADBの状態・API・ABI・画面dp/密度/font scaleを必要範囲で調査し、個人端末のデータ・アカウント・端末IDを不要に取得しない。Android 7.0/API24は64-bit対応端末/Emulatorが必要（現行APKにarmeabi-v7aはない）。API24対応と全API24端末での動作保証を区別。代表的な現行OSも候補とする。
既存アプリがある端末では、インストール済みapplication ID、versionCode、署名の互換性、テスト用/日常利用端末の区別を確認する計画を作る。同一application IDでも署名が異なると通常の上書き更新はできない。Cloud Debug証明書とローカルDebug証明書、旧APKの証明書が一致するとは仮定しない。旧版更新には署名互換の検証用旧APKと新APK・適切なversionCode条件を用意し、正式署名は別工程とする。
ADB install/uninstall、pm clear、factory reset、アプリデータ消去、既存アプリの上書き、USB debugging等の端末設定変更、実ユーザーデータの抽出、実端末への障害注入は今回許可しない。インストール・試験が必要な場合は、対象端末・APK・署名・既存アプリの状態・データ保全手段を提示し、明示承認後の別指示で行う。テスト用観戦予定・seat/note・favoriteは合成データを使う。アプリbackup除外設定を考慮し、Androidバックアップだけで復元可能とは仮定しない。

## D. 実機受入計画
既存local-codex-handover.mdを参照し、端末と利用可能なツールに合わせて具体的な操作・期待結果・証跡・優先順位を整理する。
- 初回起動、主要画面（日程/試合詳細/チーム/選手検索・絞込・詳細/お気に入り/ランキング/設定等）、画面遷移、戻る、連続操作、空・失敗状態。
- API24と代表OS、複数画面サイズ、文字倍率、TalkBack・フォーカス順序。
- 初回同期/変更なし/更新失敗/オフライン/通信復帰/キャンセル/background/resume/プロセス再生成。
- 旧版更新・DB移行・観戦予定seat/note/favorite/cacheの保持、バックアップ/復元、DB置換・active reader・WAL/SHM・OS kill。安全な隔離検証環境でのみ試験。電源断の再現ができない場合は未検証とし、破壊的試験を日常端末で実施しない。
- cold/warm startup、日程表示、検索応答、scroll/frame/jank、peak RAM/GC、同期中のUI応答。Cloud累積allocationと端末peak RAMを混同しない。同端末・同条件比較を基本にする。
- Cloudで検証済みの契約と未検証のAndroid挙動を区別。画像/ロゴ権利、署名/配布、ChatGPT担当の選手事実/正式反映は別承認。
今回の終了条件はローカル環境診断、実行可能なビルド/テスト結果、端末の選定・安全な受入手順の明確化。実機試験の実行は次の明示指示まで行わない。環境不足を隠さず、実機受入完了とは扱わない。

## E. 管理資料とGit
docs/phase0/local-01.mdに環境・検証SHA・実施結果・未実施理由・新APK情報・B-2の確認結果・端末候補・次の試験計画・必要なユーザー承認を記録。既存local-codex-handover.mdは必要範囲のみ補足。個人情報/端末シリアル/鍵/秘密/実ユーザーデータ/APK/候補player-data/巨大ログをcommitしない。
本指示をユーザーが渡した場合、開始SHAを祖先とするcodex-work/local-01への通常commit/pushのみ許可。同名branchがあれば履歴保護。main、Cloud作業branch、codex-instructions、選手データbranch変更、force push、merge、PR、release、GitHub Actions起動、APKの外部送信禁止。workflow等でpushがActions起動を招く場合は保留。git diff --check、staged check、push後remote SHA一致、main/選手データbranch不変、clean確認。
日本語で環境確認、ローカルbuild/test、差分、APK由来、端末候補・データ保全策、残件・次の実機試験の承認事項、commit SHA/push、モデル確認可否を報告して停止。実機インストール・次工程・main統合・正式配布は独断で行わない。

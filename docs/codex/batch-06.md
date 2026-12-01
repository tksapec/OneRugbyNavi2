# OneRugbyNavi2 統合バッチ06 — MAUI 11移行・最終品質・リリース準備

2026-12-02
開始: codex-work/batch-05 / d5ce9175fc7703bf44b9cc24002a82ebdf677b8e
保存先: codex-work/batch-06
main基準: ef71554180084bbbecc5575c14581e7a434b8f1c

## 共通方針
原則GPT-6 Luna・軽。必要時のみ同モデル内で推論強度を上げ、上位モデルはユーザーの明示許可。モデル確認不能なら一度報告。適用AGENTS.md、既存カスタム指示、docs/phase0/batch-05.md、progress.md、file-inventory.md、docs/player-data-maintenance.mdを確認。開始branch/HEAD/status/origin確認。別作業を破棄しない。過去調査・テストを再利用し不要なサブエージェント、反復ビルド、構想文書だけの追加を避ける。新機能追加より品質確保、実装レビューと修正、リリース準備を優先。既存アプリID、ユーザーデータ、配信URLを維持。正式player-data公開と事実データ変更はChatGPT担当。Android通知は実機検証まで保留。実機なしにUI/動作/署名確認済みとしない。

## A. .NET MAUI 11への移行（ユーザー承認済み）
ユーザーはAndroid 5・6のサポート不要と明示した。最低Android 7.0/API24への変更、および.NET MAUI 11移行を実施する。MAUI9は2026-05-12サポート終了、MAUI11は2026-11-10正式リリース、2028-05-09サポート終了。2026-12-02確認時の公式最新MAUI servicingは11.0.10。公式資料:
https://dotnet.microsoft.com/en-us/platform/support/policy/maui
https://learn.microsoft.com/en-us/dotnet/core/compatibility/maui/11/android-minimum-api-level
https://learn.microsoft.com/en-us/dotnet/maui/whats-new/dotnet-11?view=net-maui-11.0
- 公式リリース情報・互換性・SDK/workload/Android SDK/JDK要件を確認し、安定版の最新servicingに固定。SDK・workloadのバージョン体系を混同しない。プレビュー版は使用しない。
- Cloud環境へ.NET 11 SDKと対応MAUI Android workloadを副次的に導入し、既存.NET9環境を破壊しない。必要なAndroid SDK/JDKを公式要件に合わせて導入し再現可能なセットアップ手順を更新。ネットワーク/環境制約を迂回しない。
- AndroidプロジェクトのTFMをnet11.0-android、SupportedOSPlatformVersion=24へ変更。手動manifest設定があればminSdkVersion=24へ整合。Core/Infrastructure/テストも互換性を確認してnet11.0へ移行、global.json・csproj・ビルド手順を整合。targetSdkとminSdkを混同しない。targetSdkは公式workloadの対応と配布要件に従い、生成manifestから実値を報告。
- パッケージは必要最小限の互換更新。SQLite 3.53.4以上かつ既知脆弱性のないprovider構成、ネイティブABI、初期化・既存DB互換性を検証。11の既定CoreCLRを前提に公式互換性を確認し、NativeAOTは採用しない。arm64-v8a/x86_64のAPK内ライブラリを確認し、従来対応ABIの変更があれば理由を記載。
- アプリID、実データの保存パス、DB migration、Preferences、既存選手cache、観戦予定、座席・メモ、署名鍵設定は維持。既存アプリからの更新には同一署名と適切なversionCodeが必要。配布版の署名鍵を新規生成・置換・公開しない。バージョン設定は既存配布履歴を確認し、必要な変更は理由を記録。APK生成と実端末の上書き更新成功を区別。
- .NET9→10→11のbreaking changes、MAUI Shell/navigation、Android edge-to-edge/status bar、HTTP、SQLite、XAML binding、trimming/linking、async lifecycle等を対象コードと照合。残存CA1422警告は旧APIの単純抑制ではなく、対応する安全な実装へ移行。旧機能・配色・Insets/ナビバー/キーボード表示を保つ。
- 全C#テスト、Python、依存監査、Android Debug/Releaseビルド、APK manifest/ABI確認を実施。署名・Android runtimeは実機なしに確認済みとしない。移行変更を独立コミット。環境やパッケージ互換性の阻害で完了不能なら原因と再現手順を記録し、動く.NET9基準を保持してB以降の独立作業を継続。安易にminSdkを24より上げない。

## B. 観戦予定の整合性・プライバシー・UX
AttendancePlanIdentity.Createでは公式IDと試合コードにseason/categoryを含めない。attendance_plansのplan_keyは単独主キー。公式ID/コードの一意性を確認し、証明できないコードは季節/カテゴリでスコープ化。異なる試合を誤統合しない。必要なschema migrationをトランザクションで実装し、既存観戦予定・座席・メモ・変更履歴を保持。衝突は上書きせず安全に扱う。IDの後日付与は一意な証拠がある場合のみ同一予定に移行。
AttendancePlanStore.LoadAndRefreshAsyncは一覧読出し→キャッシュ参照→SaveAttendancePlanAsync(upsert)を行い、削除済みの行が遅延更新で復活する可能性がある。同期用更新を既存行に限定し、古い世代/削除済み/競合結果を破棄。登録と同期を区別。AttendancePlanPageの座席・メモ・観戦済み・シーズンチケットの操作が古いplanから全フィールドを更新するため、競合を再現しフィールド別更新または楽観的競合制御、busy制御を実装。削除・失敗・再起動・移行中断・連続タップ・日程変更・時刻未定・旧新キャッシュ競合をテスト。
個人情報をログ・共有・通信に出さない。Android自動バックアップ/device transfer設定を確認し、座席・メモを含むDBの意図しない外部バックアップを防ぐ適切な除外規則と説明を検討/実装。その他の保存データを無断で破壊しない。
観戦予定一覧の試合詳細はToMatchと空の関連配列で生成している。保存済み日程から一意に照合できるなら既存詳細と同じロゴ/公式URL/会場/放送/関連試合を利用。オフライン・照合不能は保存済み情報を使用し不足を明示。今後/終了/中止延期/時刻未定/過去未観戦の区別、日付順、長いメモ、スコア非表示、共有/読み上げ、戻る動作を確認。

## C. 翌シーズン対応と同期品質
R20: SeasonCatalog/TeamCatalogFetcherの2026固定を優先。公式シーズン識別、チームID/名称/別名、Division、チーム追加/統合/改名を季節依存として扱う。現行と過去シーズンを維持し、2026固有27チームや12/8/7を翌季に強制しない。公式取得または版管理されたデータ定義を利用。選手v2 manifestのteamsは同一season/世代に限定して利用し、選手配信未公開・通信失敗でも日程/チームを利用可能とする。coverage低下、正当な空、再編、歴史的名称を区別。翌季/再編fixtureで検証し未確認の実チーム構成は捏造しない。
R06/R19: SQLite/旧JSONの不存在・破損・スキーマ非対応・I/O・通信・部分取得・正常空を分類し、既存データ保持/失敗表示/最終成功時刻をテスト。R25の30秒がリクエスト単位か全体かを確認し、必要な総時間上限とキャンセルを設定。古い同期結果が別季UI/DBを上書きしない。画像キャッシュの総ディスク上限、破損・アニメーション画像のメモリ負荷もレビュー。

## D. 最終レビュー・リリース準備
file-inventoryの未確認ファイルから優先順位を付け、既存R01〜26の根拠・残課題を更新。R10 DI、R14 UIのスタイル/テーマ、R19全取得経路、R23仕様書の旧記述、R24テスト直リンク、R26間接依存ライセンス棚卸しを進める。過剰な抽象化や無関係な全面改修は避ける。全件未確認なら未確認範囲を明記。LICENSES/NOTICEに必要な出典・ライセンス条件を反映し法務確認と技術確認を区別。全画面の戻る/タブ/文字拡大/48dp/横画面/ダークモード/スクリーンリーダー/ネタバレ防止を静的にレビュー。実機受入試験チェックリストを用意（新規インストール、署名が同じ旧版からの更新、SQLite native runtime、DB migration、オフライン、シーズン切替、日程/選手更新、試合詳細、観戦予定、座席メモ保持、設定、UI、Android7/API24と現行Android）。実端末なしで実地試験済みとしない。選手出典不足2件と旧A区分競合3件の選手ID/氏名/チーム/問題フィールド/既存根拠を管理資料にまとめChatGPTへ引き継ぐ。選手事実データは編集・公開しない。初期v2候補の公開準備手順・公開ゲートを維持。

## E. 検証・保存
基準C#345/Python21、Debug/Release警告各1(CA1422)、v2候補1446人27チーム、旧v1既知出典不足2件。A移行確認に必要な段階ビルド以外、最終全テスト、Python、v1/v2検証、Debug/Release、脆弱性監査、APK manifest/ABI、差分チェックを可能な限りまとめる。実施記録docs/phase0/batch-06.mdとfile-inventoryを更新。A〜Dの完了度、SDK/workload/TFM/minSdk/targetSdk/ABI、警告/エラー、未確認、SHA、モデル確認可否を報告。
ユーザーが指示を渡した場合、開始SHAを祖先とするcodex-work/batch-06への通常commit/pushのみ許可。main、過去ブランチ、codex-instructions、正式player-dataへの変更、force push、merge、release、GitHub Actions起動、APK外部送信は禁止。workflow存在時はpush保留。鍵・秘密情報・APKをGitに追加しない。差分とgit diff --cached --check、remote SHA、main不変を確認。独立作業を連続実施し、障害のある項目のみ保留。完了後日本語で簡潔に報告。

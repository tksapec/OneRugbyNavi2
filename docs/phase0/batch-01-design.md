# 技術・UI設計案 (実装・実機確認前)

## アーキテクチャと移行

C#/.NET MAUIを維持し、Core (モデル・ルール・ユースケースと抽象)、Infrastructure (通信、HTML解析、同期、SQLite)、App (View/ViewModel、Shell、DI、Android) に段階分離する。まずProjectReferenceを用いたテスト可能なCoreを作り、純粋なロジックから移す。同期は取得元・シーズン・カテゴリごとの取得状況と時刻を記録し、検証後にSQLiteトランザクションで反映する。既存のお気に入り、シーズン別キャッシュ、同梱DB、選手JSONを移行前にバックアップし、バージョン管理された移行・中断復旧・旧版復帰を設計する。同期失敗時には同一シーズンの有効データを維持する。公式IDの名前空間を保持し、ID欠損には照合根拠付き暫定IDを付ける。JST、不明日時、進行・中止・延期・訂正は文字列ではなく状態として表現する。画像ファイル、配布JSON、小さな設定は用途に応じて維持する。推測による結果補完や有料APIは採用しない。

[MAUIサポートポリシー](https://dotnet.microsoft.com/en-us/platform/support/policy/maui): 9は2026-05-12終了、10は2027-05-11、11は2028-05-09。11を第一候補とし、Android minSdk 21、Android SDK/JDK、依存ライブラリ、SQLite、署名、Cloud buildの互換性を実測してから決定する。互換性が不足する場合は10の短い残存サポートかAndroid下限変更の影響を比較する。10/11のminSdk等は未検証。SDK移行とライブラリ導入は今回行わない。

## 参考候補と調査状況

[Android offline-first](https://developer.android.com/topic/architecture/data-layer/offline-first) のローカル即時表示、[Shell tabs](https://learn.microsoft.com/dotnet/maui/fundamentals/shell/tabs) のタブ履歴、[compiled bindings](https://learn.microsoft.com/dotnet/maui/fundamentals/data-binding/compiled-bindings) を候補とする。CommunityToolkit.Mvvmと標準DIを候補とするがバージョン互換性は未確認。eShop旧リポジトリはMIT、アーカイブ済み。FlashScore-Composeとsports-app-androidはGitHub API上license未表示で、コード転載しない。openscoreはAPI上MIT。これらの実コード・テスト・タグ比較は未完了で、採用を決定していない。

## UI・遷移案

下部5タブ: ホーム / 日程 / チーム / 選手 / その他。360dpで名称と48dpタップ領域を検証する。無理があればチームをホームに統合した4タブ案と比較する。各タブは独立した戻る履歴、フィルター・スクロール状態を保持する。

```text
ホーム                   日程
お気に入りの次の試合      シーズン / D1 D2 D3 入替
直近結果                 全試合 / お気に入り
今週の試合               [日付]  試合カード × N
観戦予定                 結果秘匿 / 絞り込み / 次へ
更新状況                 最終成功 / 更新・再試行
[ホーム 日程 チーム 選手 その他]
```

ホームはお気に入り未設定時に登録導線。日程は固定ヘッダーを縮小し、正式名は折返し、試合中・終了・延期・中止・未定・得点欠損を文字と状態で区別する。試合詳細は対戦・日時・会場・状態・公式リンク・観戦予定を上位に配置し、ページめくり演出は標準操作から外す。結果秘匿は詳細、共有、TalkBackにも適用する。チームにはDivision、次試合、選手、公式ページ。選手はかな・英語・ローマ字・学校・過去所属・ポジション等を維持し、デバウンス、事前正規化、検索のキャンセルと最新結果のみ表示、仮想化を検討する。観戦予定はローカル保存、変更通知は権限と実装を次段階で決定する。

読み込み・ローカル先出し・部分失敗・オフライン・初回空・再試行と最終成功時刻を明示する。色だけで状態を表さず、48dp、拡大文字、TalkBack、キーボード表示、360/412dpと横画面・タブレット、ダークモードを受入項目とする。実機未確認。操作、配色、コントラスト、画面遷移の詳細な設計と機能対応表は未完了。

判断事項: 5タブと4タブの優先、観戦予定の通知範囲、結果秘匿の共有時の扱い、Androidの最低バージョン変更の可否。

代表実コードの部分比較: [旧eShop MauiProgram.cs](https://github.com/dotnet-architecture/eshop-mobile-client/blob/dfbb42290f4a076239b64ef14f37ba4150353ca3/eShopOnContainers/MauiProgram.cs) はサービス・ViewModel・ViewをDIに登録している。依存注入の責務分離に参考になるが、寿命設定は当アプリの画面状態に合わせて判断する。[FlashScore FixturesRepository.kt](https://github.com/jakubrzeznicki/FlashScore-Compose/blob/2217fc3570113bf259e62e52f9e80ec31a99828c/core/data/src/main/java/com/example/data/fixture/repository/FixturesRepository.kt) はローカル試合データの購読とリモート取得を分離している。更新状態・競合の管理に参考になるが、Kotlin/Flow実装をそのまま移植せず、ライセンスも未確認。両プロジェクトのテストの詳細比較は未完了。

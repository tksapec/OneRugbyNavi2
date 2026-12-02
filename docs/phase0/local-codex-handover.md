# Android実機確認 引継ぎ案（ローカル移行前）

この文書は今後の受入試験案。ローカルCodex移行の決定、実機作業、配布を承認するものではない。Cloud Codex Batch13では実行していない。

## 端末・証跡

- 最低API: Android 7.0 / API 24。加えて現行の代表Android端末2世代程度。端末モデル、OS/API、画面dp、密度、font scale、APK SHA、開始/終了時刻を記録。
- Debug APKは検証にのみ使う。正式署名/配布確認はユーザー承認と正式鍵が揃った別工程。
- 画面録画/スクリーンショット、Logcat、アプリ起動/終了、計測手順、異常時の再現手順を端末個人情報なしで保存。

## 操作と受入項目

1. 初回起動、日程、試合詳細、チーム一覧、選手検索、絞込み、選手詳細、お気に入り、ランキング、メニューの各画面を開閉。連続タップ/戻る/下部navigation/スワイプ後に画面ずれ・例外・状態消失がない。
2. 小画面と大画面、横幅の異なる端末、font scale 1.0/1.3/1.5で切替。文字切れ、重なり、横はみ出し、主要ボタンの押下不能がない。
3. TalkBackでnavigation、検索filter、試合状態/得点、更新/エラー、favorite状態を読み上げ・操作。タップターゲットとフォーカス順序に重大欠落がない。
4. 初回online同期、同期中の画面操作、同一データno-change、更新失敗後の古いデータ保持、オフライン起動、復帰後再試行を実施。操作が同期待ちで固まらず、状態/最終更新時刻を判別できる。
5. foregroundからbackground、画面ロック、プロセス再生成、network切断/復帰。競合更新、重複要求、DB破損の通知がない。
6. 起動時間（冷/温）、日程画面表示、選手検索応答、リストscroll中のframe/jank、peak memory/GC、同期中UI thread応答を複数回測定し端末条件とともに保存。単一値で合否を決めず、同端末比較を併記。
7. 旧APKから更新し、SQLite schema移行、観戦予定seat/note、favorite、season/cacheを確認。アプリbackup/restoreでユーザー予定の意図したbackup除外が守られ、更新失敗時に既存DBが壊れない。
8. Debug/検証APKで問題がなければ、正式署名鍵の管理者が別途Release署名。APK SHA、署名証明書、min/target API、ABI、permissions、LICENSES、配布権利を最終APKで再確認。

## 判定

画面の主要操作・通信失敗・offline・復帰・font scale・TalkBack・SQLiteのデータ保持でblocker/critical不具合がなく、ログと証跡が揃うこと。Cloudで実施済みのvalidator、automated tests、Debug/Release build、APK static checksは実機受入れの代替にしない。

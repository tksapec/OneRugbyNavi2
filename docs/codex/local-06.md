# Local 06 — 最終APKの実機回帰・通常受入の一括確認
2026-12-05
開始: codex-work/local-05 / d7aed62f8209a026ce027ab7793aa3507c0000a2
作業・保存: codex-work/local-06
main基準: ef71554180084bbbecc5575c14581e7a434b8f1c
候補選手データ（読取専用）: player-data-review/2026-12-02 / 55949e0b6ac47d35fecfc2286908eed0f1d4d57c

## 0. 目的・方針・許可
ChatGPTはLocal05の修正差分31ファイル・主要ソース・検証資料を確認し、U01〜U04の修正内容を承認した。C#513/0/0、Python29、analyzer exit0（workspace診断案内あり）、4project NuGet検査、Debug build/Release publish成功は既往記録。最終APKはuser0へinstall成功、installed base APK hash一致、process起動確認まで。画面目視は端末lock/sleepで未完了。U01〜U03の目視実績はU04最終レビュー修正前のAPKであり、Local05受入表A02の「最終修正版で確認」は最終artifact目視完了を意味しない。今回この証拠の区別を明記する。Local05資料は履歴保持し、Local06に訂正・補足を記録する。
本工程は最終APKの実機通常受入、残存リスクの判定、次のリリース準備項目の整理までを一括で実施する。再build/reinstall/全suite/coverage/全性能ハーネス/全面監査/SDK再導入は不要。今回の新規製品/test/config/data変更は禁止。問題が確認されたら再現・根因・影響・最小修正案をまとめる。必要な修正は次回まとめて指示。途中承認を細分化せず、安全に独立実行できる作業を先に完了。ユーザーの操作が必要な箇所はできる限り一つの手順に集約。
原則GPT-6 Luna、推論強度「低」（Low/軽）。明示指定なしに変更しない。Superpowersのusing-superpowers、writing-plans、systematic-debugging、verification-before-completionを適用し、必要なら独立レビューを今回の証拠・判定に限定。実効設定と利用可否を記録。pluginが利用不能なら明記し、安全に可能な検証を進める。
開始時AGENTS.md（存在時）、status/branch/HEAD/remotes、未追跡/未commit作業、workflowを確認。隔離worktreeから開始、指示書branchは参照専用。reset --hard/git clean/強制checkout/force push禁止。参照 docs/phase0/local-01-acceptance.md、local-04.md、local-04-acceptance.md、local-05.md、local-05-acceptance.md、ui-color-guidelines.md、local-03.md。今回は資料だけ変更可能。
ユーザーが開始指示で指定端末user0の既存最終APKを使う通常UI・合成データ操作を許可した場合のみ実機操作する。インストール、上書き、uninstall、pm clear、DB直接操作、app-private data抽出、他profile操作、端末設定の自動変更、故障注入、実データ編集、外部送信は禁止。前回の上書き許可を今回の追加上書き許可とみなさない。端末に複数profileが存在することを考慮する。合成予定だけを作成・削除し、既存予定・お気に入りを変更しない。通常のcache削除も今回は許可外。正式データ公開・正式署名・配布・main統合は別承認。

## 1. 最終APK・端末確認
Local05最終検証APK:
- Local05 worktreeの bin/Release/net11.0-android/OneRugbyNavi2-v1.0.0.apk（実在pathを確認）。publish/com.tksapec.onerugbynavi2-Signed.apkと同一。
- SHA-256 A3891720C74EC62F0B9B0A74B7443EC85AD6D8F8508540FE8020A063D2CA1725、31,936,804 bytes
- package com.tksapec.onerugbynavi2、version 1.0.0 / 10000、min API24/target37/compile37、arm64-v8a/x86_64
- Android Debug signer SHA-256 9a1d8803e3cbb684d32692f2a246a9f8d63f17350855c405e63f56c736bfe8bc
- Local05中間APK 9874052C036F673E6E4152E5082968FBCD3D3A7CE549F3339F79750E24A82814 は最終対象ではない。
専用SDK %LOCALAPPDATA%/OneRugbyNavi2/tooling/android-sdk のADBを利用。既存SDK/IDE/JDK/証明書/keystore/永続環境を変更しない。dotnetを起動する場合は起動前にprocess限定DOTNET_GENERATE_ASPNET_CERTIFICATE=false（通常不要）。Local02証明書1件の不確実性は引き続き記録。
ユーザー指定の同端末user0（前回Android15/API35/arm64-v8a/1080x2400）を確認。ユーザー自身がロックを解除し、ADB接続・USBデバッグ承認を行う。lockの回避、自動解除、PIN取得、端末設定変更を行わない。ADBが使えない場合、端末操作不要の資料確認と試験準備を進めた上で、必要操作をまとめて報告する。
package metadataとinstalled base APK hash/sizeを前回と同じ非侵襲的な方法で照合。APK codeの読取確認とprivate data抽出は別物。対象端末・user・hashが一致しない場合は再installせず保留。serial/アカウント/個人データは記録しない。実際のtheme/font scale/画面条件を記録。最終APKで起動し、ホームの実表示と未処理例外の有無を確認。

## 2. U01〜U04の最終実機回帰
- U01: D1/D2/D3の各試合カードで年月日・曜日・時刻・節・カテゴリ・ロゴ・会場・得点が適切。スクロールしても日付が分かる。シーズン年跨ぎ、時刻未定/曖昧日付、過去/今後/結果非表示、フィルタ/次の試合へ。存在しない日程・未定fixtureを作り出さない。自動testの確認範囲は別記。
- U02: Home/Schedule/Teams/Players/More、MatchDetail/AttendancePlan/PlayerDetail/Filters/Ranking/Info等の表示可能な主要画面と選択/非選択/警告/空/disabled/ロード状態。既存themeの下で文字・背景・ラベル・状態の整合性、長い名前や日時の折返しを確認。ユーザーが可能な場合はlight/dark両方、font scale 1.0/1.3/1.5、TalkBackを手動切替して試験し、元の設定へユーザー自身が戻す。各設定でユーザーに何度も細かい操作依頼をせず、まとめた手順を提示。設定を変更できない場合は現条件で確認し残件化。Core色pairのcontrast testは実画面全要素の適合証明ではない。匿名化画面証跡を安全なローカル場所へ保存し、ユーザー確認に使えるpathを記録。画像をGitへ登録/外部送信しない。
- U03: 合成予定でHome→予定一覧→MatchDetail→Home、Schedule、他タブ、Back、同一tab再選択/連続切替、予定一覧から解除、詳細から解除、確認キャンセル、画面復帰。AppShellの対象2ページからのroot route正規化により選択tabと内容が一致するか、他tabのBack stackが壊れないか、タブ連打時に例外/操作不能がないか確認。コード上async void handlerのGoToAsync失敗やreentrancyも具体的な症状があれば調査。正常なstack保持と不整合を区別し、単なる推測で修正しない。元のC18保護と合成予定の保持を維持。
- U04: 選手一覧、検索/絞込/詳細、手動更新中の離脱復帰・再操作（過大通信しない）、更新結果と表示保持。Local05確認時にv2配信branch player-dataがなくmanifest404、main v1 revision2026-11-22は同梱2026-12-01より古い。未公開/古い公開データを拒否する正確な案内は仕様どおりで、通信失敗やプログラム障害と区別する。現状を必要なら読取GETで一度照合。v2導入後404/rollbackは端末にv2 cacheがないので既往自動test証拠と区別し、実機で無理に再現しない。未配信データの正式公開、v2 marker/cache操作、候補直接参照、URL変更、rollback拒否解除はしない。

## 3. A01〜A15の通常受入を一括で進める
Local01の原始受入表を基準に、Local04/05実績との累積表を作成。各caseについて今回実測、既往実測（APK hashを区別）、自動testのみ、未実施を区別する。A02は元々stale fixture操作安全性が含まれるため、U03 tab修正だけでA02全部PASSにしない。A03のD1/D2/D3画面表示だけで同code異対戦・5カテゴリ条件までPASSにしない。
- A01/A05: 一意に識別可能な試合を選び、既存予定がないことを画面で確認してから合成予定を1件作る。合成seat/note/attended/season-ticketを設定、日程再表示・画面切替・アプリ通常終了/再起動・日程通常更新後の表示保全を確認。終了時は自ら作った予定だけUI解除。既存お気に入りが維持されることを確認。DB byte比較・cache削除は今回対象外。実ユーザー情報を記録しない。
- A02/A03/A04: 上記U03と通常UIで確認できるstale表示・操作安全性を確認。合成同code異対戦、Repository読込障害、DB比較は隔離fixture/別許可が必要な未実施範囲として保持。
- A06/A07/A08/A09/A10: 上記U01〜U04、日程・選手・チームロゴ、全主要画面、背景/復帰・Back・通常終了/再起動をまとめて確認。ユーザーが手動でオフライン切替と復帰を行える場合のみ、キャッシュ保持/再試行/エラー表示を確認。通信遮断中に実データ変更を行わない。破損cache・v2導入後の404/rollback・部分失敗の故障注入は隔離環境の残件。A07の未公開/旧v1拒否は現行配信条件による制約であり更新成功とは異なる。
- A11/A15: 旧版移行・backup/restore・WAL/active reader/rollback/電源断などは今回の通常操作では実施禁止。以前の同一version上書きとお気に入り表示は完全データ保全の証明ではない。残リスク、既存Cloud/Windowsテスト証拠、別途必要な隔離端末/旧APK/同署名/合成データ保全計画をまとめ、重要度と実施可否を明記。API24や別画面サイズも実端末がない場合は未確認。無断でEmulatorや仮想化設定を導入しない。
- A12: 現画面条件のlight/dark/文字拡大/TalkBackの可能範囲を実測。読み上げを確認できなければ未実施。
- A13: 既存端末・同APKの通常操作を使い、可能なら起動/日程表示/選手検索/scroll/UI応答/メモリを簡易計測（同条件3回程度、測定法・条件・値を記録）。測定が別設定・強制停止・追加ツールを必要とするなら該当指標を保留。冷起動/温起動の定義を区別し、推測で数値を作らない。比較対象がなければ改善率を断定しない。
- A14: 最終installed APKのhash照合、対象ユーザー/端末・既存データ操作範囲確認。今回は追加installなし。既存の試験承認を超えない。
重大なデータ損失、誤操作、起動不能、操作不能が見つかったら該当操作を停止。安全な他の独立項目は続ける。全受入完了を目的に未実施をPASSへ変えない。新たな問題は優先度、再現性、根拠、影響、最小修正案を集約して報告。

## 4. 残工程の整理とGit
docs/phase0/local-06.md、local-06-acceptance.md（U01〜U04とA01〜A15の累積判定、最終APKの実測証拠、前回中間APK実績の区別、環境、未確認理由、重大度と対応必要性）を追加。配色の画面証跡はローカルpathと確認内容だけ記録。新規コード問題がなければ通常実機受入を終了できるか評価し、残る隔離試験/正式選手データの事実・出典確認/配信手順/正式署名・配布権/main統合の計画をまとめる。候補revision11の機械validator合格は個別選手事実の確認ではない。既知v1代表歴出典不足2件、v2未公開を残件として保持し、正式データ/branch/配信先は変更しない。公開・配布・統合・正式署名を独断で開始しない。
固定開始SHAの子孫としてcodex-work/local-06へ資料のみ通常commit/push。main、Cloud、Local01〜05、codex-instructions、選手候補/配信branch変更禁止。force push/merge/PR/release/GitHub Actions起動禁止。workflowでpush起動する場合は保留。秘密/PII/端末serial/実データ/鍵/SDK/APK/画像/動画/巨大ログをcommitしない。diff check、製品/test/config/data blob不変、remote SHA一致、保護branch不変、clean確認。
日本語で最終APKと実機結果、U01〜U04、A01〜A15累積、重大度別問題、未実施、今後の必要な作業・承認、Superpowers/モデル、commit/remote SHAを報告して停止する。追加Batch・製品修正・再build・端末上書き・正式配布を独断で行わない。

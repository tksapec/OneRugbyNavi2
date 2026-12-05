# Local 04 — Android実機・隔離Emulatorの受入検証

2026-12-05
開始: codex-work/local-03 / 13807cbbc973b0bc7b685c8f873e243118690423
APK/test source: 20af529656d14940bc1077a9dafaf62d5848c032
Cloud製品基準: codex-work/batch-20 / 4086ad91ff2d02b17c60303ada746d1eefc635ca
作業・保存: codex-work/local-04
main基準: ef71554180084bbbecc5575c14581e7a434b8f1c
選手候補（読取専用）: player-data-review/2026-12-02 / 55949e0b6ac47d35fecfc2286908eed0f1d4d57c

## 0. 方針・権限
ChatGPTはLocal03のtest差分と検証記録を確認し、Windows統合検証・APK静的検証を承認した。C#464/464、Python29/29、両v2 validator、analyzer、4project脆弱性scan、Debug/Release成功。Android実動作は未確認。今回、既存の検証APKを使用し、実機受入を可能な限り一括実行する。実行できない試験は根拠と必要な次の操作を記録し、他の安全な作業は継続する。再度の全体監査、全suite/coverage/性能ハーネス再実行、SDK再導入、無用なAPK再buildを行わない。
原則GPT-6 Luna・推論強度「低」（Low/軽）。ユーザー明示指定なしに変更しない。Superpowersのusing-superpowers、writing-plans、systematic-debugging、verification-before-completion、必要に応じrequesting-code-review/receiving-code-reviewを使用。実効モデル/skill/独立レビューの確認可否を明記。利用不能な場合は理由を記録し、可能な安全な検証を進める。
開始時にAGENTS.md（存在する場合）、ユーザー指示、実作業場所、git status/HEAD/branch/remotes、未追跡・未commit差分、workflowを確認。指示書branch参照専用、merge禁止。既存作業の破棄、reset --hard、git clean、強制checkout/force push禁止。新規worktreeを使用する場合もLocal03 APKは元の実在パスから読取使用。
参照: docs/phase0/local-01-acceptance.md（A01〜A15）、local-02.md、local-03.md、local-03-acceptance.md、local-codex-handover.md、current-specification.md、batch-20.md。端末実動作とCloud/Windowsの自動testを混同しない。
今回許可するrepo変更は検証記録・受入表の追加/補足のみ。製品C#/XAML、test、設定、SDK指定、依存、選手データ、.gitattributes、manifest、NOTICEを変更しない。重大不具合を発見した場合は再現・根因・影響・最小修正案を記録。製品修正は別承認。main統合、正式署名、配布、選手データ正式反映は別工程。

## 1. APK・環境の事前確認
Local03 APKを読み取り、実在path、SHA-256、size、署名、package、version、API/ABI、permissionsを照合する。
- 基準path: C:\Users\e1399\source\repos\tksapec\OneRugbyNavi2-local-03\bin\Release\net11.0-android\OneRugbyNavi2-v1.0.0.apk（publish/com.tksapec.onerugbynavi2-Signed.apkとの同一性も確認）
- 31,920,420 bytes、SHA-256 E7169FBB516FB9FDBEA14EE1F4CB8E50F0CB5E285D6377E77539A786D0B4018D
- app ID com.tksapec.onerugbynavi2、1.0.0 / 10000、min API24、target/compile37、arm64-v8a/x86_64
- Android Debug certificate SHA-256 9a1d8803e3cbb684d32692f2a246a9f8d63f17350855c405e63f56c736bfe8bc（Cloud Debug署名とは異なる）
- assets/LICENSES.txt 26,425 bytes、SHA-256 146eda24abf115f7839547c6f23737cb8e4e5421c2593e42bd713ee29bf8467c
- backup rules/data extraction rulesのdatabase除外等はLocal03記録を確認。
APK欠損・hash不一致・署名不一致の場合はinstallを止め、原因と再buildの必要性を報告。任意の古いAPKに置換しない。署名互換性を推測しない。今回のために再build/再署名する必要は通常ない。
専用SDK root %LOCALAPPDATA%\OneRugbyNavi2\tooling\android-sdk のplatform-tools/adb.exeとbuild-tools/37.0.0のaapt/apksignerを使用する。既存SDK/IDE/.NET/Java/証明書を変更しない。dotnetを起動する必要がある場合は起動前に必ずprocess限定DOTNET_GENERATE_ASPNET_CERTIFICATE=falseを設定する。既存証明書やdebug keystoreの削除・trust・再作成は禁止。既往Local02の証明書1件の不確実性は解消済みとしない。

## 2. 端末選定・インストール安全ゲート（必須）
ユーザーが本指示を渡す際に「専用試験端末への新規インストールと合成データによる通常操作を許可」と明示した場合のみ、以下の限定操作を実施する。ユーザーが試験専用として指定したAndroid端末または既存の隔離Emulatorのみ対象。単にADBに1台表示されることを試験専用端末の証拠としない。USB接続/USB debugging承認/Emulator準備はユーザー側で実施。新規Emulator/Hyper-V等の導入・端末設定変更は許可外。ADB無接続の場合は再接続手順を提示し、必要な操作を1回分にまとめて停止する。
端末のOS/API、対応ABI、画面dp/density/font scale、対象packageの存在を必要範囲で読取確認。シリアルはADB対象指定に必要なときだけprocess内利用し、Git/記録/報告に含めない。アカウント/個人データ/他アプリ一覧を不要に取得しない。API24以上かつ対応64-bit ABI。API24実機が無ければ実測範囲を限定して記録。
許可対象は新規インストールのみ。対象packageが既に存在する場合は、たとえ署名・versionが同じでも上書きinstallしない。既存アプリ/データ保全が必要な別工程とする。試験専用環境でもOS自動restore等で既存データが復元されている可能性がある場合は試験を中止し、ユーザーに別の安全な試験環境を求める。日常使用端末、対象未指定、複数台で対象不明、互換性不明、署名/hash不一致の場合はinstall禁止。
新規installは明示許可、専用端末確認、package不存在、APK整合性、API/ABI適合の全条件成立後に限り、ADB対象を明示し通常adb installを使用（-r/-d等の上書き・downgrade禁止）。install時刻/exit code/対象匿名ラベルを記録。失敗時は原因調査のみ。uninstall、pm clear、factory reset、root/権限変更、設定変更、実データ抽出、既存DB書換え、障害注入は許可しない。試験終了後も勝手にアプリ削除しない。
試験中のデータは合成座席・メモ・観戦予定・お気に入りのみ。外部共有/カレンダーへの登録確定/購入等の実サービス上の作用を伴う操作をしない。端末のnetwork/機内モード/font scale/TalkBack等の設定切替が必要な場合はユーザーが手動で操作する（Codexが勝手に変更しない）。通信監視や証跡取得は試験アプリに限定、個人情報を収集しない。

## 3. 受入試験（A01〜A15の一括実施）
Local01受入表を引き継ぎ、各項目の前提、操作、期待結果、実結果、証跡、合否、未実施理由を記録。A14安全ゲートを最初に確認。検証端末・APKに変更がなければ同一セッションで可能な全項目を進める。途中承認のための細分化をしない。ユーザー手動操作が必要なものは1つのチェックリストに集約し、ADB/UI automationで確認可能なものを先行する。利用可能なツールを確認し、無断のAppium等導入をしない。
A01/A05（P0）: 通常UIで合成観戦予定を作成、seat/note/attended/season-ticketを設定。画面再表示・再起動・アプリの通常のキャッシュ削除機能・日程更新後も保持されるか確認。観戦予定DB全体の削除を行わない。Release APKでDB読取権限がない場合は画面による確認だけを記録し、root化/run-as回避や実DB抽出をしない。
A02/A03/A04（P0）: 古い画面・競合・同code別対戦・全5カテゴリ・読込障害。実データや公式サイトを改変せず、通常UIで自然に確認できる範囲だけ実施。合成fixture/障害注入が必要なケースは既存Cloud/Windowsの自動test証拠と端末未確認を区別し別承認へ。誤った対戦に個人メモが結び付く等の疑いがあればデータ操作を止める。
A06/A07/A08/A09/A10（P1）: 起動、ホーム、日程、試合詳細、チーム、選手一覧/検索/filter/詳細、お気に入り、ランキング、メニュー/設定、戻る/連続操作、画面離脱復帰、選手更新中の再表示、通常の通信失敗/復帰、season切替、画像fallback、背景・復帰を確認。公式サイトへの過大連続リクエスト、TLS/HTTP改変、候補revision11公開・差替えは禁止。v2 unavailable/部分失敗/不正画像を自然に再現できない場合は未確認にする。外部ブラウザ起動確認は可能だが外部送信・カレンダー確定は行わない。オフライン等はユーザーによる設定操作が可能な場合に実施。プロセス再生成は試験アプリの通常終了・再起動で確認し、強制的な障害注入と区別。
A11/A15（P1）: 旧APKからの上書き更新・migration、WAL/active reader/OS kill/電源断、backup/restoreは今回の新規install許可には含まれない。Windows/Cloudでの合成テスト証拠とAndroid未確認を分け、専用端末/旧APK/同署名/合成データ保全/復元の計画を示す。追加承認前に旧版install/上書き/破壊試験をしない。通常利用におけるデータ保持はA01/A05で確認。
A12（P2）: 実端末の現在の画面条件で文字切れ、重なり、操作性、focus順を確認。異なる画面幅/font scale 1.0/1.3/1.5、TalkBack、API24/代表OSは実際に用意できた条件のみ。設定切替・追加端末はユーザーに手順をまとめる。静的コード/スクリーンショットから読み上げ成功を断定しない。
A13（P2）: 同一端末・同一APK・同条件で安全な測定方法を用い、可能なら冷/温起動、日程表示、検索応答、scroll/jank、peak memory/GC、同期中UI応答を複数回測定。cold/warmの定義・測定方法・回数・測定限界を明記。既存アプリや端末の設定を変えない。Cloud累積allocationと実端末peak RAMを混同しない。性能目標達成のための改修は別承認。
実行中のP0/P1問題は優先度、再現条件、期待/実結果、影響、根拠を記録。重大なデータ損失や誤操作、クラッシュ連発が疑われる場合は該当操作を止める。再現試験は隔離環境で安全な範囲のみ。必要に応じSuperpowersで原因分析、最小修正案まで作成（実装禁止）。

## 4. 記録・判定・Git
docs/phase0/local-04.md と docs/phase0/local-04-acceptance.md に、対象SHA/検証APKの実測hash・署名/端末匿名条件/実施日時/手順/全A01〜A15の合格・不合格・一部確認・未実施/証拠/不具合/残件を記録する。PASSには実測根拠が必要。未確認を合格にしない。画面/Logcat等は試験アプリに限定し、個人情報/座席の実データ/アカウント/端末serial/秘密を除く。生ログ・動画・APK・実DBはGitに入れない。安全なローカル証跡の実在pathと必要範囲の要約を記録。全項目受入完了と、今回の新規インストール・通常操作範囲の完了を明確に区別する。
ユーザーが本指示を渡した場合、固定開始SHAを祖先とするcodex-work/local-04への検証資料のみの通常commit/pushを許可する。同名branchがあれば履歴保護。main、Cloud、Local01〜03、codex-instructions、選手候補branch変更、force push、merge、PR、release、GitHub Actions起動、外部送信は禁止。workflowがpushで起動する場合は保留。diff check、製品/test/data blob不変、remote SHA一致、保護branch不変、clean確認。
日本語で端末試験の実施・未実施、APK実測、A01〜A15、重大度別問題、手動操作/別承認事項（可能な限りまとめる）、Superpowers/モデル、commit/remote SHAを報告して停止する。既知v1出典不足2件、候補revision11の事実確認/正式反映、正式署名・配布権、main統合は引き続き別工程。重大問題がなければ実機未確認項目の優先度と最終統合までの具体的な残作業を提示する。製品修正、破壊的試験、正式配布を独断で開始しない。

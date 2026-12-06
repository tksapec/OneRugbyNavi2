# Local 12 実施記録

実施日: 2026-12-06 (JST)

## 結果

作業branch `codex-work/local-12` は指定base `267308e1ff15d403c44275dc80320b0e426a3161` から作成した。指示書branchの `docs/codex/local-12.md` は確認済みSHA `5b8f494fec2f5ff881f3ef603b29588a678e1eca` を確認した。

U07の原因仮説は、Shellがtabごとのnavigation stackを保持する一方、既存補正が遷移元画面の型だけを見ていたこと。別tabからMoreを再選択したケースで遷移元はMore子画面ではないため補正が働かず、Moreの保持stack上の観戦予定が残る構造と考えられる。実機画面を取得できなかったため、これはコードとユーザー報告から導いた構造上の仮説であり、端末での再現は未確認。

Moreへの再入時だけMore rootへ戻す。More子画面（観戦予定/Ranking/Info）から別tabへ移る際はShellの保持stackに任せ、選択先履歴をrootへ消さない。既存MatchDetail起点の補正と明示push routeは維持した。

AttendancePlan、Ranking、Infoに48dp以上の操作領域を持つ共通「戻る」導線を追加した。観戦予定の保存・DB/schema/key/controller、選手データ、manifest/URL、ロゴ、権限、依存、version、署名設定は変更していない。

## 独立レビュー

GPT-6 Luna / Lowによるread-only独立レビューを実施した。Critical指摘なし。Important指摘として、初期案でInfo/Rankingから別tabへ移ると遷移先stackをrootへ戻す経路があった。さらに最終whole-branch reviewではAttendancePlanから別tabへの同様の履歴消去可能性が指摘された。各修正はテストを先に失敗させてから修正した。追加したAttendancePlan履歴テストは修正前8件失敗し、修正後Focused route/header/U06 testsは50件、全C# suiteは551件成功。原因記録は仮説として留保した。修正差分のscoped re-reviewではCritical/Importantなし。Minorとしてテスト名の範囲が現在のtest casesより狭い点、実Shell/Android動作をhelper testで証明できない点が残る。前者は軽微な名前の明瞭さ、後者は画面取得不能による受入未確認であり、後者は手動確認待ちとする。

Minor残件: helper/source-contract testは実際のMAUI Shell stack、Android Back、端末アクセシビリティtreeの実行時動作を保証しない。端末画面を取得できなかったため未確認として残す。

## テスト・ビルド

- C# `OneRugbyNavi2.Core.Tests`: 551 passed / 0 failed / 0 skipped。公開済みrevision 11のcandidate manifestを指定して実行。
- Python: 29 passed。
- `dotnet format analyzers ... --verify-no-changes`: 成功。workspace load warning 1件。
- 4 projectのNuGet vulnerable package check: 脆弱packageなし。
- Debug clean/buildとRelease clean/publish: 成功、0 warning / 0 error。専用の既存.NET/Android SDK・JDKを使い、dotnet processごとに証明書生成を無効化。既存Android debug keystoreとCurrentUser証明書storeはbuild前後で不変。
- Release APK: `com.tksapec.onerugbynavi2` version 1.0.0 / code 10000、min API 24、target/compile API 37、arm64-v8aとx86_64。サイズ 32,625,066 bytes、最終SHA-256 `e48960fdf0939518f822d1f663cd23edba3957a935668bfd58c28e6b7c839146`。
- APK署名検証成功。署名fingerprint、permission set、backup除外設定、LICENSES.txt (26,425 bytes) を照合。両ABIのAPK内 `libassembly-store.so` は16,384 byte位置以降が対応する生成storeとbyte-identical。3つの製品assemblyもABI間で一致。
- 公開済みplayer-data commit `e8af3cf1eff1c8ce66538f4b62bcbbac655eed56` を候補manifest検証に使用。製品データを変更・再公開していない。

## 実機と選手更新

許可済み端末のuser 0に最終APKを上書きインストールし、再ビルド後のインストール済みbase APKのSHA-256が生成APKと一致することを確認した。これはパッケージ転送・導入確認であり、画面受入の証拠ではない。

ユーザーはアプリを開いたと報告したが、foreground判定と画面hierarchyの取得は成立しなかった。画面調査を打ち切り、推測タップや既存データ操作は行っていない。合成予定は作成していない。More/予定/Ranking/Infoの遷移、Back、U06操作、ロゴ・お気に入り表示、既存予定の維持はこのAPKで目視未確認。

選手データの通常アプリ内更新は未実施。アプリ内の結果画面を確認できず、revision 11、1,451人、27 teamsを通常UI操作で受け入れ確認できていない。integration test合格を端末更新成功として扱わない。手動手順は[Local 12受入記録](local-12-acceptance.md)に記載。

端末固有ID、profile、個人情報、画面/XML、fixture値は記録に含めていない。

## Git

この記録と受入記録は作業branchに追加し、通常commit/pushする。main、player-data、instruction branchは変更しない。push後のremote SHAとworktree状態を最終報告で示す。

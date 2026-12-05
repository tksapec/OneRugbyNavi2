# Local 04 — Android実機受入確認

実施日: 2026-12-05 (JST)

- 指示書: `docs/codex/local-04.md` @ `b80458419ede20fffc14c864a91889a8b4115a1b` (読取専用)
- 開始: `codex-work/local-03` @ `13807cbbc973b0bc7b685c8f873e243118690423`
- APK/test source: `20af529656d14940bc1077a9dafaf62d5848c032`
- 製品基準: `codex-work/batch-20` @ `4086ad91ff2d02b17c60303ada746d1eefc635ca`
- 選手候補 (読取専用): `player-data-review/2026-12-02` @ `55949e0b6ac47d35fecfc2286908eed0f1d4d57c`
- 作業・保存: `codex-work/local-04`
- 端末: ユーザー指定のUSBデバッグ実機1台。端末serialは記録しない。

## 実施範囲と判定

ユーザーから、この端末へのAPK上書きと合成データによる通常操作を許可されたため、Local03で検証済みの既存APKを`adb install -r --user 0`で更新した。Package Managerでは元の対象packageがuser 0および追加profileに存在していた。インストール成功後、user 0でversion 1.0.0/code10000、min API24、target API37を確認した。追加profileへは操作していない。

実機でホーム、D1/D2/D3の日程、試合詳細、観戦予定、チーム、選手、その他の画面を確認した。D2の架空データではなく、通常表示された公式日程の試合を使い、合成の座席・メモを追加した。座席/メモ/観戦済み/シーズンチケット状態は画面の再表示後にも残った。試験終了時にこの合成予定だけをアプリUIで解除し、観戦予定一覧が空になること、再起動後のホームで元のお気に入り試合が残り、次の観戦予定が空であることを確認した。既存のお気に入りを編集せず、アプリデータ全体の消去や既存予定の編集・削除はしていない。

すべての受入項目が完了したわけではない。A01の通常操作、A03のD1/D2/D3表示、A10の基本画面遷移などは確認したが、A02相当の画面遷移で、下部タブの選択表示だけが変化して遷移元の観戦予定詳細が残る現象を一度確認した。予定一覧では削除済みで、アプリを再起動するとホームも正常表示となり、合成予定は残っていなかった。初回の再現は不確かで、再起動後の同条件再現は未実施。データ残存ではなく画面遷移/表示状態の疑いとして記録する。製品コード修正は許可範囲外のため行っていない。

## APK照合

APKを再buildせず読み取り、Local03 artifactとpublishコピーの同一性を確認した。

| 項目 | 実測値 |
|---|---|
| APK | `C:\Users\e1399\source\repos\tksapec\OneRugbyNavi2-local-03\bin\Release\net11.0-android\OneRugbyNavi2-v1.0.0.apk` |
| size / SHA-256 | 31,920,420 bytes / `E7169FBB516FB9FDBEA14EE1F4CB8E50F0CB5E285D6377E77539A786D0B4018D` |
| publishコピー | 同size・同SHA-256 |
| package / version | `com.tksapec.onerugbynavi2` / `1.0.0` (`10000`) |
| min / target / compile API | 24 / 37 / 37 |
| APK ABI | `arm64-v8a`, `x86_64` |
| 署名 | Android Debug、certificate SHA-256 `9a1d8803e3cbb684d32692f2a246a9f8d63f17350855c405e63f56c736bfe8bc` |
| permissions | `INTERNET`, `ACCESS_NETWORK_STATE`, MAUI dynamic receiver permission |

端末はAndroid 15/API35、arm64-v8a対応、物理解像度1080x2400、density override 446 dpi、font scale 1.0。APKは端末API/ABIに適合。更新結果はADBの`Success`。APK自体は変更していない。

## A01〜A15受入表

未実施/部分確認は合格を意味しない。Windows/Cloud自動testやAPK静的検証を実機結果に代用していない。

| ID / 優先度 | 判定 | 実施結果・根拠 |
|---|---|---|
| A01 / P0 | 部分確認 | D2試合から合成予定を追加。座席`LOCAL04-TEST-SEAT`、メモ`LOCAL04-SYNTHETIC-NOTE`、観戦済み、シーズンチケット使用を設定し、画面遷移・日程再表示後に保持を確認。最終的に合成予定だけを解除し、一覧空、再起動後ホームの予定なしを確認。通常再起動前の保持、キャッシュ操作後の保持は未確認。 |
| A02 / P0 | 部分確認・要調査 | 予定一覧の削除確認後、一覧には予定がなかったが、タブ操作時に詳細画面の内容が残って見える現象が一度あった。アプリを離れて再起動後は正常ホーム、合成予定なし。初回事象の再現条件・根因は未確定、同条件再試験なし。データ損失/残存を示す証拠はない。 |
| A03 / P0 | 部分確認 | 通常の日程でD1、D2、D3を選択し、それぞれ該当カテゴリのfixtureカードを確認。5カテゴリ横断や同match code別fixtureの合成ケースは未実施。 |
| A04 / P0 | 未実施 | 障害注入や読込障害条件は作っていない。 |
| A05 / P0 | 部分確認 | 合成予定の座席・メモ・状態が画面再表示および日程の再表示後も見えた。アプリ内キャッシュ操作後の確認、DB直接比較は未実施。 |
| A06 / P1 | 部分確認 | 選手検索画面と選手一覧を表示し、1,446人の現表示を確認。画面上は選手データ更新失敗と表示。更新中の離脱/復帰、重複操作、更新成功は未確認。 |
| A07 / P1 | 未実施 | v2 unavailable時のv1 fallback条件は自然発生せず。候補revision11は導入・公開していない。 |
| A08 / P1 | 部分確認 | 通常状態で日程のシーズン表示と更新操作を確認。機内モード/通信状態を変えてのoffline/復帰試験は未実施。端末network設定は変更していない。 |
| A09 / P1 | 部分確認 | 日程/チーム画面でチームロゴを表示。画像fallback、破損cache、再取得の検証は未実施。 |
| A10 / P1 | 部分確認 | 起動、ホーム、日程、詳細、観戦予定、チーム、選手、その他を通常UIで表示。再起動後のホーム表示も確認。戻る/連続操作やバックグラウンド復帰の網羅は未実施。 |
| A11 / P1 | 部分確認・範囲制限 | ユーザーの上書き許可により同一versionCode APKを`adb install -r`で更新。install成功とPackage Manager上のmetadata、既存ホームのお気に入り表示を確認。既存DBのbyte-level比較、restore/backup、migration整合性は未確認。 |
| A12 / P2 | 部分確認 | API35、1080x2400、density override446、font scale1.0でホーム/日程/詳細/予定/チーム/選手/その他の画面を確認。確認画像で主要テキストの明白な切れ/重なりなし。focus順、TalkBack、他倍率/画面/APIは未確認。 |
| A13 / P2 | 未実施 | 定量性能計測なし。 |
| A14 / P0 | 完了 (上書き許可後) | APK hash/署名/package/API/ABIと端末API/ABIを照合。既存package検出後にユーザーが上書きを明示許可し、user0への`adb install -r`成功を確認。追加profileには操作せず。 |
| A15 / P1 | 未実施・別工程 | WAL/active-reader/rollback/障害試験なし。 |

### 観戦予定・対戦関連の確認

- D2のfixtureはマツダスカイアクティブズ広島対川越狭山セコムラガッツ、2026/12/12 13:00、Balcom BMW Stadium、match code `2026D20103`として表示された。
- 観戦予定一覧の「試合詳細」から開いた詳細は日程の対戦・カテゴリ・節・会場と一致し、誤った対戦へのメモ結合は観察されなかった。
- ホームのネスト画面上に古い予定詳細が残って見える事象はA02に記録。アプリ再起動後にはホームの「観戦予定なし」と既存お気に入りの次試合を確認。これは初回事象が再現されていないため、UI遷移の問題として要調査であり、データ破損とは断定しない。
- 試験で追加した座席・メモ・予定は、アプリの「観戦予定から解除」で削除し、一覧空を確認。アプリデータ消去、予定DB直接操作、他の予定削除なし。

### 画面証跡

画面確認中にスクリーンショットをローカルTempへ一時保存して目視し、確認後に本作業で作成した一時画像を削除した。画像はGitに含めておらず、現在保持していない。端末serialやユーザー情報を画像ファイル名に含めていない。

## 未完了事項・リスク

- A02のタブ操作時の遷移元詳細表示を同じ条件で再現し、画面遷移とstate更新を調査する。製品修正は別承認。
- A01/A05は通常再起動とキャッシュ操作後の画面保持、A03は5カテゴリ/同code別fixture、A04は障害条件、A06/A07/A08/A09は指定条件が自然または許可された形で成立する場合に継続。
- A11は上書きinstall後のbyte-levelデータ比較やbackup/restoreを実施していないため、DB完全保全・migration正当性は断定しない。
- A12のTalkBack/focus順・異倍率・他OS、A13の定量性能、A15の破壊的/WAL試験は未確認。A15は隔離fixtureと保全計画を伴う別工程。
- 選手更新画面に失敗表示があり、現表示の再確認性・更新成功は確認できていない。
- 既知v1出典不足2件、候補revision11の事実確認/正式反映、正式署名・配布権、main統合は引き続き別工程。

## Git・制約

変更対象は検証記録・受入表のみ。製品/test/config/SDK指定/選手データ/APKは変更しない。開始SHAを祖先とする`codex-work/local-04`への通常commit/pushのみ行う。main、Cloud、Local01〜03、instruction/data branchesの変更、force push、merge、PR/release、GitHub Actions起動は行わない。開始時の製品worktreeにはworkflowがなく、今回のcommit内容もworkflowを含めない。

Superpowers `using-superpowers`, `using-git-worktrees`, `writing-plans`, `systematic-debugging`, `verification-before-completion`を使用。planは受入指示書そのものを実行計画とし、別plan fileは追加していない。実効モデル/推論強度はruntime metadataから確認できない。独立reviewerは起動していない（製品コード変更なし、記録差分のみ）。

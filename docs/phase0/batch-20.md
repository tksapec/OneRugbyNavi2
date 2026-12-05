# Batch 20 — 限定修正・Cloud最終検証

作業日: 2026-12-05

## 対象と制約

- 固定指示書 `docs/codex/batch-20.md` at `9673abb24d5f37d947363a5b8ed1d65526255c01`。
- 開始 `codex-work/batch-19` / `e4717992fcf6b1a5788e5fee8ba66ac5617ad4bc`。作業 `codex-work/batch-20`。
- C18〜C21に限定。main、Batch 1〜19、codex-instructions、選手データブランチと製品選手データは変更していない。GitHub Actions、PR、merge、release、正式署名は行っていない。
- Superpowers `using-superpowers`, `writing-plans`, `executing-plans`, `systematic-debugging`, `test-driven-development`, `requesting-code-review`, `verification-before-completion`, `finishing-a-development-branch`を適用。計画は[`../superpowers/plans/2026-12-05-batch-20.md`](../superpowers/plans/2026-12-05-batch-20.md)。
- 実行環境からメインモデルと推論強度を取得できず、GPT-6 Luna / Lowを使用したかは断定しない。独立レビュアーも同じくモデル設定不明と回答。ユーザー/AGENTSのモデル上限は超えず、確認不能な利用実績を推測しない。

## C18 — 観戦予定の識別と更新・解除保護

**判定: 指摘成立。** 旧コードは公式IDのない予定をseason/category/code由来のPlanKeyだけで現在候補と比較していた。旧対戦が消え、別対戦が同じcodeを持つ唯一候補になると一致扱いされる。Repositoryのrefreshは更新時刻だけを楽観確認し、fixtureの意味的一致を検証しなかった。通常詳細画面はkey存在だけで登録済み表示を決め、keyのみの削除はstale page競合に弱かった。

**再現:** 新しいmatcher試験を先に実行。旧予定Aと同じcode・異なる相手の候補Bだけを渡すと、旧実装はindex 0を返した（期待null）。Fallback keyの区切り文字を異なるdate/kickoff分割へ入れると旧`PlanKey`文字列は同一になった。C19の再現は下記。

**修正:** 保存済みPlanKeyは変更せず、provisional照合にseason/category、match code、home/awayの一致を要求し、codeがない場合はdate/kickoff/home/away全てを照合する。公式IDが存在するときはseason/category内のID一致を優先し、正当な日程変更を許容する。Schedule uniqueness identityでは区切り要素をURI escapeし、codeと両チームを含める。Repository refreshは保存行と更新予定のfixture意味的一致をtransaction内で再確認し、別対戦へのrefreshをrollbackする。新しい条件付き削除APIは同一gate/transaction内でfixtureと更新時刻を比較し、DELETE SQLにもkey/timestamp条件を付ける。通常試合詳細は保存予定をsemantic照合し、DB読込中・失敗・別fixture key衝突時には操作を無効化し、解除直前もsnapshotで条件付き削除する。保存済み予定詳細からの明示的なself edit/removeは維持。

**検証:** all five categories（D1/D2/D3/Replacement/Other）のcode再利用、公式ID日程変更、fallback区切り衝突、古い更新時刻、異なるfixture refresh/delete、seat/note/attended/season-ticket保護をC# testsで確認。異なる相手を含む同一code候補集合では元の対戦だけを選び、別対戦Bだけでは一致しない。

**制約:** 実画面navigation、端末DB障害、実公式fixtureでの実データ発生はCloudでは未確認。保護動作のsynthetic SQLiteおよびmatcher testsを根拠とする。

## C19 — malformed catalog cacheからのprevious復旧

**判定: 指摘成立。** SHA整合済みcurrent envelope内の`categoryDefinitions: null`はJSON parserと選手行検証を通り、`DefinitionsEqual`の`actual.Count`で`NullReferenceException`となって読込経路外へ漏れた。そのためprevious fallbackが止まる。

**再現:** 実fixtureでrevision 7→8の2世代を作成し、currentのcategory shapeをnullにしてcatalog SHA-256を再計算した。旧実装の`LoadCachedAsync`が`DefinitionsEqual`からNullReferenceExceptionで失敗し、previousへのfallbackに到達しないことを確認。

**修正:** category/legacy definition dictionaryと各season listを明示的にnull検査し、不一致をcache-invalid (`false`)として扱う。広範囲例外catchやmanifest検証の弱化はしていない。

**検証:** hash整合済みの`categoryDefinitions:null`、`legacyCategoryCodes:null`、season list nullの3ケースすべてでprevious revision 7へfallback。通常/静的cache loaderの両方で読込後、次のvalid revision 9更新と再読込が成功。v2 manifest・catalog一致、既存parser suiteとhash mismatch等を全suiteで回帰確認。

## C20 — 選手データ更新中の画面離脱・復帰

**判定: 指摘成立。** `_loading`は初期ロードだけを示し、更新処理中を区別しない。OnAppearingでloaded pageのボタンが再有効化されるため、画面を離れて戻ると二重UI workflowを起動し得る。非表示で完了した更新もpicker/list検索のUI更新を開始する。

**修正:** Coreに小さな`PlayerCatalogPageUpdateState`を追加し、初回load、catalog update、page visibility、非表示完了後のpending UI反映を独立管理する。更新開始はbutton表示状態だけに依存せずstateで排他。共有updateはnavigationでcancelしない。hidden completionでは有効なcatalog/state/statusだけを保持し、picker/list/search UIを触らずpending化。再表示時に最新catalogと既存検索条件を反映し、activity/buttonを復帰。

**検証:** state unit testsで離脱・復帰中の二重起動拒否、hidden completionのdeferred refresh、初回loadとの排他、完了後retryを決定的に確認。ページ既存の24時間success/30分auto-attempt抑制と検索状態保持のコード経路を差分レビューした。端末での実navigation/TalkBackは未確認。

## C21 — previous世代が存在する場合の容量超過

**判定: 不足していた試験を追加。製品修正不要。** 旧テストはprevious不存在状態だった。

**検証:** revision 7と8の両方をactivationしcurrent/previous/marker bytesを記録。32MiB+1の一度の合成activation拒否後に3ファイル全てbyte-for-byte一致。current revision 8読込、保存previous envelopeを独立rootへ複写してrevision 7読込を確認。その後revision 9のvalid retry成功。重複する巨大境界allocationは増やしていない。

## 独立レビュー

Superpowers手順を使った別レビュアーがC18〜C20を読取レビュー。初回レビューに追加指摘なし。追補レビューでC18詳細画面のDBエラー後に「確認中」文言が残るP2を検出。状態理由を優先表示し、ボタン有効性とアクセシビリティhintを同期する処理を追加し、レビュアーが再確認して解消・追加指摘なしとした。環境再接続後の現行C18〜C21差分も別レビュアーが確認し追加指摘なし。レビュアーによるtest/buildは未実施。

## 最終検証

最終値、APK/assembly lineage、test source hashは[`coverage-batch-20.md`](coverage-batch-20.md)と[`apk-artifact-license-batch-20.md`](apk-artifact-license-batch-20.md)。Cloud SDKは11.0.100 / workload set 11.0.100.1 / MAUI Android 11。Debug・Releaseはsingle-node/node reuse無効/shared compilation無効でclean実行。

## 残る受入事項と判定

Cloudで可能なC18–C21、test、analyzer、脆弱性確認、clean build、APK静的系譜確認を実施した。C18のDB transaction rollbackは合成SQLiteで確認。v1 catalog validatorの既知代表歴出典不足2件は開始branchから残るデータ課題で、player-data修正は禁止されるため未変更。

API24実機install/update、画面navigation、TalkBack、WAL/active reader/電源断、Android backup/restore、正式署名・ストア配布権は未検証。これらを含むローカル受入手順を[`local-codex-handover.md`](local-codex-handover.md)へ追記した。Cloud内に独立して実行可能なC18–C21作業の未完了はない。これは実機受入完了、正式配布、main統合、Local移行実施の承認ではない。

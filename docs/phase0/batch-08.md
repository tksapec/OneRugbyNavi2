# 統合バッチ08 実施結果

実施日: 2026-12-02 (UTC)
作業ブランチ: `codex-work/batch-08`
開始コミット: `a0a71720c8c7a636c64ec90f47308d499e6b460b`
対象main SHA: `ef71554180084bbbecc5575c14581e7a434b8f1c`（開始時参照）
選手データ候補: `55949e0b6ac47d35fecfc2286908eed0f1d4d57c` revision 11（読み取り専用）

## R01〜R26判定要約

| ID | Batch 08時点 | 今回確認/残課題 |
|---|---|---|
| R01 | 対応済み | .NET/MAUI 11とAPI24。Debug/Release再ビルド成功 |
| R02 | 部分対応 | season世代ガード維持。全シーズン競合の実機再現なし |
| R03 | 対応済み（既往） | 既存表示保持ロジック維持。関連差分なし |
| R04 | 対応済み（既往） | JST/カレンダー既往を維持。端末動作未確認 |
| R05 | 部分対応 | category別成功時刻/部分保持既往。表示日時の実機確認なし |
| R06 | 改善済み（既往） | キャッシュ破損理由分類の実機ストレージ試験なし |
| R07 | 対応済み（既往） | 内部season key維持 |
| R08 | 部分確認 | 文字入力毎検索の既往対策を維持。性能再測定なし |
| R09 | 対応済み（既往） | Shell route維持。実端末戻り履歴なし |
| R10 | 改善済み | linked 4ソースをCore/Infrastructure/project referenceへ変更。全画面service DI統一は残る |
| R11 | 技術検証合格 | revision11 v2/Python/C#配信通過。個人事実確認と公開は保留 |
| R12 | 部分確認 | 画像上限の既往実装を維持。メモリ実測なし |
| R13 | 対応済み（既往） | 試合時刻順を維持 |
| R14 | 部分改善 | 共通タップ領域/テーマ適用。全スタイル重複棚卸しは残る |
| R15 | 未確認 | swipe/ページ演出のAndroid入力は実機必須 |
| R16 | 対応済み（既往） | 観戦予定matcher既往を維持 |
| R17 | 部分対応 | category別保持を維持。公式取得時点の実データ検証なし |
| R18 | 対応済み（既往） | 得点/終了判定に今回変更なし |
| R19 | 部分確認 | 詳細取得失敗状態既往を維持。全破損形状は未検証 |
| R20 | 部分改善 | 同季verified manifestから昇格可能。2027公式編成未公開で実データなし |
| R21 | 対応済み（既往） | DB初期化single-flight既往を維持。端末反復起動なし |
| R22 | 未確認 | ランキング再試行UIは実機確認・実装評価未完 |
| R23 | 部分改善 | 現行スナップショット更新。旧仕様全文の逐条確認は未完 |
| R24 | 改善済み | テスト直リンク4件除去、Core/Infrastructure project refsへ変更 |
| R25 | 対応済み（既往） | 60秒deadline/timeout/cancellation既往を維持 |
| R26 | 部分改善 | APK収録Glide noticeを追加確認。全依存・画像権利の法務確認は未完 |

## 実施内容

- revision 11を既存Python v2 validator、ローカル更新公開ゲート、C#実製品配信検証器で確認。詳細は [player-data-revision-11-review.md](player-data-revision-11-review.md)。候補データ自体は製品ブランチへコピーしていない。
- C#とPythonのvalidator間で不足していた`externalIds.leagueone`とcanonical League One IDの整合性検証を追加。非object player行をvalidatorが異常終了する経路も、明確な入力エラーとして失敗するよう修正。テストで修正前の受入れ漏れを再現した。
- 公式ランキングWebViewのURL許可条件が、HTTPSでもユーザー情報付きURLや非標準ポートを通すケースをテストで再現して修正。HTTPS・標準ポート・公式ホスト境界に限定した。
- verified player manifestのteam定義を、全shard検証後に同季・revision一致条件でチーム一覧へ利用するようにした。27チーム/3 division照合を要求し、欠落・重複・別季は完全カタログにしない。該当シーズンの配信データがない場合は既存のpartial保護を維持する。
- 次季チームの公式一覧候補 `https://league-one.jp/team/?year=2027` と `/content/team/2027` は両方404。実チーム編成は未確定として補完しない。未来季では未検証ロゴを表示しない。
- `ScheduleCacheStore`と`ScheduleViewModel`をInfrastructure、`FavoriteTeamLogic`をCoreへ移し、テストの製品ファイル直接Compileリンク4件を除去した。`TeamLogoResolver`はMAUI画像キャッシュ境界に縮小し、純粋なlookupをCoreの`TeamLogoCatalog`へ分離。SQLite path/ロゴlookupを注入可能にし、`TeamCatalogFetcher`のDI登録漏れを補った。
- 共通操作領域を48dp目標へ引き上げ、対象ページでテーマ適用を補完。注意色のコントラストを静的計算で改善し、現行仕様スナップショットとファイル確認台帳を更新した。
- APK実物を確認し、AndroidXライセンス同梱に加え、Glide 5.0.7の上流NOTICEを`LICENSES.txt`へ追加。公式ライセンス本文をAPK assetsへ収録したことを確認した。配布権利の法的承認ではない。

## コードレビューの範囲

Batch 07のファイル台帳をBatch 08へ引き継ぎ、変更ファイルと関連するネットワーク境界、選手manifest検証、チーム一覧生成、DI/SQLite境界、テスト結合をレビューした。既存301 tracked filesを含む台帳は `file-inventory.md`。その記録は「今回全ファイルを逐行再レビュー済み」を意味しない。未変更の画面、Android固有設定、スクリプト、画像資産、仕様履歴には既往結果参照・構造確認・部分確認が残り、全コードの逐行レビューは未完了である。台帳に今回差分ファイルごとの確認区分と、対象外/未確認項目を記録した。

### 重要な修正と根拠

| 対象 | 再現/根拠 | 対応 |
|---|---|---|
| 選手外部ID | canonical `leagueOnePlayerId`と`externalIds.leagueone`が異なってもrelease validator/clientが受け入れる入力を回帰テストで再現 | Python validator/buildとC#配信検証で拒否、整合性テストを追加 |
| 不正player型 | 非object行でvalidatorが通常のデータエラーでなく例外終了する入力をテスト | 不正データエラーとして失敗閉鎖 |
| ランキングURL | `https://user@league-one.jp/...` と `https://league-one.jp:8443/...` を許可するテストで再現 | userinfo/任意portを拒否し、公式HTTPSホストに限定 |
| テスト境界 | 4ソースをテストプロジェクトが直接Compile Includeし、本番プロジェクト構成の検証になっていなかった | Core/Infrastructureに分離してproject reference経由でテスト |
| 新季チーム | 公式2027一覧が未公開。manifestには同季の検証済み27チーム定義がある場合のみ利用可 | manifest全検証後のseason-aware catalogを導入。未確認シーズンを作らない |

R01〜R26の継続状況は上の修正・根拠と `file-inventory.md` を参照。R15等エミュレータが必要な項目や、全旧仕様行の逐条突合せは未確認として残した。全API、メモリ、検索速度などの性能計測を実機実測したとは扱わない。

## revision 11データ受入れ

- Python v2正式validator: exit 0、2026-27/revision 11/1,451人/27チーム/27 shard。27件のハッシュ・byteLength照合成功。ID重複・canonical外部ID不整合・出典ギャップ・legacyカテゴリ競合は0。確認済みカテゴリA-1 1048、A-2 156、B 124、C 53、カテゴリ未確認70。
- `update_player_data_v2.py`ローカル公開ゲート: 一時領域で同一データ置換を使いexit 0、revision 11→12、変更0、出典ギャップ0、legacy競合0。ドラフトは破棄。
- C#実製品配信経路: revision11候補ロードとseason manifest由来27チーム生成を含むC#全テストで成功。
- legacy v1 validatorは別の既知結果としてexit 1。製品ブランチのv1 catalog 1,446人で代表歴出典不足2件。revision11 v2合格とは混同しない。
- 自動検証は構造と契約の合格であり、個人の情報・出典内容の事実確認や正式公開承認ではない。候補は未公開で、未確認70人を含む。データの公開可否はChatGPTの個別事実確認を経て判断する。

## UI/UX、セキュリティ、仕様、依存

静的ソース確認では対象ボタン/状態操作の最小サイズを48dp目標にし、複数ページのテーマ適用を明示した。注意文字色`#7A4E00`は`#FFF3D9`に対して静的計算でコントラスト比6.54:1（変更前`#B26A00`は3.85:1）。画面キャプチャ、文字拡大、TalkBack、横画面、実タップ領域、遷移履歴、実Android描画はクラウドに端末/Emulatorがないため未確認。全アクセシビリティ監査を完了とはしない。

公式ランキングURLのallowlistを強化。観戦メモは従来どおりローカル保存だが、Androidバックアップ/復元時のプライバシー実動作は実機確認が必要。全ネットワーク取得元、外部ブラウザリンク、画像URL redirect/プライベートhostを含むネットワーク総点検は未完了。

現行仕様注記に.NET/MAUI 11、API24/API37、ABI、オフライン日程、選手データ独立配信、次季未確認時のpartial扱い、通知未対応を記した。歴史的仕様本文は削除していない。NuGet vulnerability auditはapi.nuget.org由来の3プロジェクトで脆弱パッケージなし。APKへGlide noticesを含めたが、ロゴ等画像の利用権、全ネイティブ依存の法務評価、正式配布署名は未確認。

## 検証結果

| 検証 | 結果 |
|---|---|
| C#全テスト | 366 passed / 0 failed / 0 skipped（候補revision11実配信テスト有効化） |
| Python unittest | 24 passed / 0 failed / 0 skipped |
| v2正式validator | exit 0、詳細はデータ受入れ節 |
| local release gate | exit 0、revision11→12合成ドラフト、変更なし |
| legacy v1 validator | exit 1、既知代表歴出典不足2件 |
| Android Debug | 成功、0 warnings / 0 errors |
| Android Release publish | 成功、0 warnings / 0 errors |
| NuGet vulnerability audit | api.nuget.org取得パッケージに脆弱性なし（Core/Infrastructure/App） |
| APK | 31,899,940 bytes、SHA-256 `95c2bbe2542946b13d8073aa98628c6dccb848c91ab75a28caa8037e37b7a88c`。package `com.tksapec.onerugbynavi2`、versionCode 10000/versionName 1.0.0、minSdk24/targetSdk37、ABI arm64-v8a/x86_64、Android Debug証明書（SHA-256 `9d840b5d4d2bac5e53a315284aef5200187a46711ff7dcd80f432ffbe0e0cb51`）。`assets/LICENSES.txt`とAndroidXライセンスを確認。APKはGitへ追加しない |
| diff checks | 差分レビュー/commit前に`git diff --check`と`git diff --cached --check`を実施 |
| coverage | collector未導入。以前の実行で`XPlat Code Coverage` collectorが見つからないことを確認し、依存追加はしていない。行/分岐coverage未測定 |

## 制約・次工程

- Emulator/KVM/Android端末なし。APKインストール、画面キャプチャ、Appium/UIテスト、実機レイアウト/アクセシビリティ/性能、API24実機、ライフサイクルとバックアップ挙動は未確認。
- 2027-28公式チーム一覧候補URLは404で、次季実編成・移籍確定情報は確認できず。revision11は2026-27のみ。
- 全301既存ファイルの逐行レビュー、全画面アクセシビリティ、全依存の法律レビュー、カバレッジは未完。
- 選手事実情報の事実確認と正式配信、公式ロゴ/写真の配布権、正式署名/releaseは対象外。GitHub Actionsは起動しない。
- 実装による性能値の比較、全キャッシュ破損形状の実機回復、未変更画面の総合回帰確認は未完。

作業ブランチのコミットSHAとPush後のremote確認結果はGit履歴および最終報告で確認する。

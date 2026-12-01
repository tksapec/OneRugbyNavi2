# 全27チーム 2026-27 選手登録データ読み戻し検証

対象: 2026-12-02 JST revision 10 (0ea327846e88135100ca3c3a20a8a9ca17854517) の全27シャードと revision 11 の成田パス訂正。
結果: 1,451レコード、うち公式区分1,381（95.18%）。A-1 1,048、A-2 156、B 124、C 53、未確認70。内部ID重複0、非空リーグID重複0、正規化氏名＋生年月日の完全一致重複0。合計3,289,186 bytes。全シャードをGitHubから読み戻し、UTF-8バイト数、SHA-256、人数、チームID、季節、schemaVersion、所属・division・active、日付形式、出典URL/発行者/対象field、公式カテゴリの出典、代表歴出典欠落をJavaScriptで検証。成田149のmanifestハッシュ転記1文字誤りを検出し、実際のblobを正しいSHA256名へ参照変更した（revision 11、他26シャードは不変）。誤名ファイルは参照対象外。

|チームID|人数|A-1|A-2|B|C|未確認|
|---|---:|---:|---:|---:|---:|---:|
|123|63|47|8|5|3|0|
|124|56|36|8|8|3|1|
|125|50|36|4|5|3|2|
|126|57|34|12|4|2|5|
|127|51|31|10|6|3|1|
|128|56|37|9|6|3|1|
|129|54|31|7|6|1|9|
|130|59|37|13|7|2|0|
|131|56|39|10|2|3|2|
|132|54|37|7|6|2|2|
|133|52|36|5|5|3|3|
|134|54|39|5|6|3|1|
|135|46|30|5|6|3|2|
|136|50|39|4|7|0|0|
|137|62|43|6|0|0|13|
|138|54|34|10|5|3|2|
|139|44|29|6|4|3|2|
|140|53|38|5|7|3|0|
|141|55|46|3|4|2|0|
|142|53|43|2|5|2|1|
|143|49|39|2|3|1|4|
|144|54|42|4|6|2|0|
|145|44|41|0|1|0|2|
|146|50|41|2|5|1|1|
|147|50|46|0|3|0|1|
|148|57|41|5|0|0|11|
|149|68|56|4|2|2|4|

## 未確認一覧
チームID / 選手名 / 内部ID。公式名簿での未掲載には登録審査中等の可能性があるため、所属や退団を断定しない。日付不一致、表記差は個別照合する。

- 124 / 佐藤 健人 / leagueone-124-13785
- 125 / サム・K・ジェフリーズ / leagueone-125-sam_j.html
- 125 / テビタ タタフ / leagueone-125-tevita.html
- 126 / ソアニ・ヴィケナ / leagueone-126-1883
- 126 / フィン・プラス / leagueone-126-1887
- 126 / マーカス・ディーエイカー / leagueone-126-1890
- 126 / タナ・トゥハカライナ / leagueone-126-1546
- 126 / ジョーダン・ペタイア / leagueone-126-1889
- 127 / アタアタ・モエアキオラ / leagueone-127-ataata_moeakiola
- 128 / 中森 隆太 / leagueone-128-ryuta-nakamori
- 129 / アトゥナイサ・モリ / leagueone-129-atunaisa_moli
- 129 / 木村 星南 / leagueone-129-sena_kimura
- 129 / 原田 衛 / leagueone-129-mamoru_harada
- 129 / マイケル・ストーバーグ / leagueone-129-michael_stolberg
- 129 / ワーナー・ディアンズ / leagueone-129-warner_dearns
- 129 / ジャック・デンプシー / leagueone-129-jack_dempsey
- 129 / 松永 拓朗 / leagueone-129-takuro_matsunaga
- 129 / デイヴィッド・ハヴィリ / leagueone-129-david_havili
- 129 / 時任 凜空 / leagueone-129-riku_tokito
- 131 / 田中 元珠 / rugbydb-129-17456
- 131 / テビタ・ロフランド / leagueone-131-tavita-loughland
- 132 / ブラッド・ウェバー / leagueone-132-brad-weber
- 132 / ティム・カーダル / rugbydb-132-26536
- 133 / ヴィリアメ・タカヤワ / leagueone-133-viliame_takayawa.html
- 133 / ナサニエル・ポレ / leagueone-133-nathaniel-pole
- 133 / カート・エクランド / leagueone-133-kurt-eklund
- 134 / ラズロー・ソード / leagueone-134-sword.html
- 135 / フランシス・スラ・シアオシ / rugbydb-135-26496
- 135 / 柴田凌光 / rugbydb-135-4143
- 137 / マヘ・ヴァイラヌ / rugbydb-137-21070
- 137 / エド・ホームズ / rugbydb-137-32942
- 137 / シオネ・タリトゥイ / rugbydb-137-13440
- 137 / ビリー・バーンズ / rugbydb-137-13356
- 137 / チャールズ・ピウタウ / rugbydb-137-21672
- 137 / テレンス・へプテマ / rugbydb-137-9880
- 137 / シアレ・ピウタウ / rugbydb-137-2032
- 137 / ノア・フォスター / rugbydb-137-32943
- 137 / エッセンドン・トゥイトゥポウ / rugbydb-137-32944
- 137 / アラン・クレイグ / club-137-allan-craig
- 137 / サム・ノック / club-137-sam-nock
- 137 / ルーカス・キャシュモア / club-137-lucas-cashmore
- 137 / コール・フォーブス / club-137-cole-forbes
- 138 / レスリー・ファイバ / leagueone-138-レスリーファイバ
- 138 / ティアン・トーマスウィーラー / leagueone-138-484411
- 139 / 岡 新之助タフォキタウ / leagueone-139-shinnosuke-tafokitau-oka
- 139 / ネスタ・マヒナ / rugbydb-139-18113
- 142 / セタ タマニバル / leagueone-142-403
- 143 / 小山田 裕悟 / leagueone-143-yugo-oyamada
- 143 / オスカー・コラー / club-143-oscar-koller
- 143 / テビタ・ラトゥー / club-143-tevita-latu
- 143 / ジョーダン・トレイナー / club-143-jordan-trainor
- 145 / オリー・ハーベイ / leagueone-145-6797
- 145 / フィナウ マカヴァハ / leagueone-145-6779
- 146 / 金山 忠次 / leagueone-146-tadatsugu-kanayama.php
- 147 / ジェイソン・ロバートソン / leagueone-147-jason-robertson
- 148 / 前田 土芽 / leagueone-148-84
- 148 / 金 智成 / leagueone-148-106
- 148 / 石井 銀河 / leagueone-148-113
- 148 / シタレキ タウファ マキシ / leagueone-148-118
- 148 / 小畑健太郎 / leagueone-148-124
- 148 / 岩田 英一郎 / leagueone-148-142
- 148 / ソロモナ タイレル / club-148-solomona-tyrell
- 148 / ソセフォファカタヴァ / club-148-sosefo-fakatava
- 148 / リサラ　アマナキレレイ / club-148-amanaki-lisala
- 148 / 大熊 陽介 / club-148-yosuke-okuma
- 148 / 木村 大輝 / club-148-daiki-kimura
- 149 / 新屋 快 / leagueone-149-17
- 149 / ウィル・タッカー / leagueone-149-20
- 149 / イラエ シモネ / leagueone-149-63
- 149 / マヌエル・ラス / leagueone-149-66

## 制約
既存Python validatorの実行環境はGitHubへのネットワーク/DNSアクセス不可。上記は独自の読み戻し検証であり、既存validatorの実行を代替したとは主張しない。生年月日差（トヨタ58名等）は情報源間の不一致があるため値を保持。全選手の代表歴・過去所属・退団等の網羅的検証は未完了。公式登録データの公開許可と配信前validatorを確認してから正式player-dataを更新する。アプリ、mainは未変更。

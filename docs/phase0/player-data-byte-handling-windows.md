# Windowsでのbyte-sensitiveな配信データの扱い

## 契約

`player-data/manifest.json`と`player-data/**/*.json`のshardは、manifestの`byteLength`およびSHA-256で完全なbyte列を検証する。改行の正規化を含む内容変換は不可。`.gitattributes`の`/player-data/**/*.json -text`はこのbranchでのcheckout/archive変換を防ぐ。`LICENSES.txt`もAPK内コピーとGit原本の一致が既存契約のため`/LICENSES.txt -text`を適用する。これらはGitの既存blobを変更しない。

`player-data-review/2026-12-02`など、今回の属性を持たない過去の固定branchは、Windowsで`git archive`するとglobal `core.autocrlf=true`によりJSONが変換され得る。候補branchへ無断で属性commitを追加しないこと。

## 固定branchからraw blobを安全に取得

PowerShellの`Get-Content` / `Set-Content`、native commandのtext redirection、encoding指定のないtext pipelineでJSONのbytesを転送しない。Pythonのbinary stdoutをそのまま`Path.write_bytes`へ渡す。

```python
from pathlib import Path
import subprocess

revision = "55949e0b6ac47d35fecfc2286908eed0f1d4d57c"
relative_path = "player-data/snapshots/2026-27/teams/123/da70dc9f5a70b3a7cb8cc832f106382eda7f44d74ffc8b73b2dadfaae444a6f5.json"
destination = Path(r"C:\Users\<user>\AppData\Local\Temp\candidate-shard.json")
raw = subprocess.run(
    ["git", "cat-file", "blob", f"{revision}:{relative_path}"],
    check=True,
    stdout=subprocess.PIPE,
).stdout
destination.write_bytes(raw)
```

manifestをraw blobから読み、manifestが列挙する全shardを同じ方法で一時rootへ書き出す。validator前に全shardのbyte length / SHA-256をmanifestと照合し、その後validatorを実行する。ファイル名、manifest、validator条件を変更して不一致を隠さない。

PowerShell経由の`git archive`を使う場合は、対象commitに`-text`属性があるか先に確認する。過去branchで属性がないときは、archive作成時に一時プロセス限定で`core.autocrlf=false`を指定し、archive memberのraw hashとmanifestを照合する。より明確な方法は上記`git cat-file`のbinary取得。

## 今回の確認値

- global Git設定は`core.autocrlf=true`。変更していない。
- Local 01のcandidate shard: Git blob `afe6fd84318271f69d67a4367329223b9022c1d9`は150,082 bytes / SHA-256 `da70dc9f5a70b3a7cb8cc832f106382eda7f44d74ffc8b73b2dadfaae444a6f5`。同じ候補を属性なしで`git archive`したtar memberは150,083 bytes / SHA-256 `e07cdbd3ad13722cb6d972a1b6454cfd7786c79cd5f3e8adb7f7713cc4189167`。`core.autocrlf=false`で作成したarchive memberはGit blobと一致し、tar展開前にarchive生成時点で変換されていた。
- 固定Batch20 productのteam123 shard Git blob: 123,070 bytes / SHA-256 `c9c50f043209ed4c0db9f2de4b2199fa5545650819f2f5b5de1b52777611d581`。manifestと一致。
- `LICENSES.txt` Git blob: 26,425 bytes / SHA-256 `146eda24abf115f7839547c6f23737cb8e4e5421c2593e42bd713ee29bf8467c`。属性なしWindows checkoutでは26,937 bytesだった。
- gitattributes追加後は`core.autocrlf=true` / `false`の両方で新規worktree checkoutとproduct archiveの対象JSON・LICENSESがraw blobと一致。

選手データbranchへの属性適用・commit、candidate shard修正、データ公開は別途承認を必要とする。

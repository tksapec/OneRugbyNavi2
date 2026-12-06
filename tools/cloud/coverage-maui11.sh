#!/usr/bin/env bash
set -euo pipefail

repo_root=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
cd "$repo_root"
source tools/cloud/env-maui11.sh

coverage_tool_dir="${TMPDIR:-/tmp}/onerugbynavi2-dotnet-coverage-18.12.0"
coverage_tool="$coverage_tool_dir/dotnet-coverage"
coverage_output="${1:-${TMPDIR:-/tmp}/onerugbynavi2-batch11-coverage.cobertura.xml}"
settings_file="${TMPDIR:-/tmp}/onerugbynavi2-batch11-coverage-settings.xml"

if [[ ! -x "$coverage_tool" ]]; then
    dotnet tool install dotnet-coverage --version 18.12.0 --tool-path "$coverage_tool_dir"
fi

cat > "$settings_file" <<'XML'
<Configuration>
  <CodeCoverage>
    <ModulePaths>
      <Include>
        <ModulePath>.*OneRugbyNavi2\.Core\.dll$</ModulePath>
        <ModulePath>.*OneRugbyNavi2\.Infrastructure\.dll$</ModulePath>
      </Include>
    </ModulePaths>
    <Attributes>
      <Exclude>
        <Attribute>^System\.CodeDom\.Compiler\.GeneratedCodeAttribute$</Attribute>
        <Attribute>^System\.Runtime\.CompilerServices\.CompilerGeneratedAttribute$</Attribute>
      </Exclude>
    </Attributes>
  </CodeCoverage>
</Configuration>
XML

mkdir -p "$(dirname "$coverage_output")"
"$coverage_tool" collect \
    "dotnet test tests/OneRugbyNavi2.Core.Tests/OneRugbyNavi2.Core.Tests.csproj --no-restore --logger console;verbosity=minimal" \
    --settings "$settings_file" \
    --output-format cobertura \
    --output "$coverage_output" \
    --nologo

python3 - "$coverage_output" <<'PY'
import sys
import xml.etree.ElementTree as ET

root = ET.parse(sys.argv[1]).getroot()
print(f"Combined Core + Infrastructure: lines {float(root.attrib['line-rate']):.1%}, branches {float(root.attrib['branch-rate']):.1%}")
packages = root.find("packages")
if packages is None:
    raise SystemExit("Cobertura report has no <packages> element")
for package in packages.findall("package"):
    print(f"{package.attrib['name']}: lines {float(package.attrib['line-rate']):.1%}, branches {float(package.attrib['branch-rate']):.1%}")
if not packages.findall("package"):
    raise SystemExit("Cobertura report has no package metrics")
PY

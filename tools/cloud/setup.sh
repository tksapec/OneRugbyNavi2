#!/usr/bin/env bash
set -euo pipefail
repo=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
source "$repo/tools/cloud/env.sh"
[ "$(uname -m)" = x86_64 ] || { echo 'Only Linux x86_64 is supported.' >&2; exit 1; }
[ "$(uname -s)" = Linux ] || { echo 'Only Linux is supported.' >&2; exit 1; }
for cmd in curl python3 tar unzip dpkg-deb; do command -v "$cmd" >/dev/null || { echo "Missing prerequisite: $cmd" >&2; exit 1; }; done
mkdir -p "$CLOUD_TOOLING_ROOT" "$DOTNET_CLI_HOME" "$NUGET_PACKAGES" "$ANDROID_USER_HOME"
fetch() {
  local url=$1 file=$2 algorithm=$3 expected=$4 tmp
  if [ -f "$file" ] && python3 - "$file" "$algorithm" "$expected" <<'PY'
import hashlib, sys
with open(sys.argv[1], 'rb') as f: actual=hashlib.file_digest(f,sys.argv[2]).hexdigest()
sys.exit(0 if actual==sys.argv[3] else 1)
PY
  then return; fi
  [ ! -e "$file" ] || { echo "Existing archive checksum mismatch: $file; preserve and resolve manually." >&2; return 1; }
  tmp=$(mktemp "$CLOUD_TOOLING_ROOT/download.XXXXXXXX")
  if ! curl --fail --location --retry 2 --connect-timeout 20 --max-time 900 "$url" -o "$tmp"; then rm -f "$tmp"; return 1; fi
  if ! python3 - "$tmp" "$algorithm" "$expected" <<'PY'
import hashlib, sys
with open(sys.argv[1], 'rb') as f: actual=hashlib.file_digest(f,sys.argv[2]).hexdigest()
sys.exit(0 if actual==sys.argv[3] else 1)
PY
  then echo "Checksum mismatch: $url" >&2; rm -f "$tmp"; return 1; fi
  mv "$tmp" "$file"
}
if [ ! -x "$DOTNET_ROOT/dotnet" ]; then
  if [ -d "$DOTNET_ROOT" ] && [ -n "$(ls -A "$DOTNET_ROOT")" ]; then echo "Existing incomplete .NET directory; resolve manually." >&2; exit 1; fi
  fetch https://builds.dotnet.microsoft.com/dotnet/Sdk/9.0.318/dotnet-sdk-9.0.318-linux-x64.tar.gz "$CLOUD_TOOLING_ROOT/dotnet-sdk.tar.gz" sha512 e8685293a3512178e0de1bb3c1663e31fdf9d761af705094bf833cc1ff6b9a18c543aa4141f0216503c98039c719585a6d32905b0bbb3279e93b7e7616e047c3
  mkdir -p "$DOTNET_ROOT"; tar -xzf "$CLOUD_TOOLING_ROOT/dotnet-sdk.tar.gz" -C "$DOTNET_ROOT"
fi
"$DOTNET_ROOT/dotnet" --list-sdks | grep -q '^9\.0\.318 ' || { echo 'SDK 9.0.318 is required; existing installation was not modified.' >&2; exit 1; }
if [ ! -x "$JAVA_HOME/bin/jar" ]; then
  if [ "$JAVA_HOME" != "$CLOUD_TOOLING_ROOT/jdk17/usr/lib/jvm/msopenjdk-17-amd64" ]; then echo "Custom JAVA_HOME is missing a JDK: $JAVA_HOME; install it or unset JAVA_HOME." >&2; exit 1; fi
  if [ -d "$CLOUD_TOOLING_ROOT/jdk17" ] && [ -n "$(ls -A "$CLOUD_TOOLING_ROOT/jdk17")" ]; then echo "Existing incomplete JDK directory; resolve manually." >&2; exit 1; fi
  fetch https://packages.microsoft.com/repos/microsoft-debian-bookworm-prod/pool/main/m/msopenjdk-17/msopenjdk-17_17.0.20.1-1_amd64.deb "$CLOUD_TOOLING_ROOT/jdk17.deb" sha256 264b078dae839511d08b285957667d18c5bec5e3b17b79e34b7f0bcf4853a855
  mkdir -p "$CLOUD_TOOLING_ROOT/jdk17"; dpkg-deb -x "$CLOUD_TOOLING_ROOT/jdk17.deb" "$CLOUD_TOOLING_ROOT/jdk17"
fi
if [ ! -x "$ANDROID_HOME/cmdline-tools/19.0/bin/sdkmanager" ]; then
  fetch https://dl.google.com/android/repository/commandlinetools-linux-13114758_latest.zip "$CLOUD_TOOLING_ROOT/android-tools19.zip" sha1 5fdcc763663eefb86a5b8879697aa6088b041e70
  staging=$(mktemp -d "$CLOUD_TOOLING_ROOT/android-tools.XXXXXXXX")
  unzip -q "$CLOUD_TOOLING_ROOT/android-tools19.zip" -d "$staging"
  mkdir -p "$ANDROID_HOME/cmdline-tools"
  [ ! -e "$ANDROID_HOME/cmdline-tools/19.0" ] || { echo 'Existing incomplete Android tools; resolve manually.' >&2; exit 1; }
  mv "$staging/cmdline-tools" "$ANDROID_HOME/cmdline-tools/19.0"; rmdir "$staging"
fi
cd "$CLOUD_TOOLING_ROOT"
[ "$(dotnet --version)" = 9.0.318 ] || { echo "Selected .NET SDK must be 9.0.318; check the selected DOTNET_ROOT." >&2; exit 1; }
if ! dotnet workload list | grep -q '^maui-android[[:space:]]'; then
  cache="$CLOUD_TOOLING_ROOT/workload-cache"; mkdir -p "$cache"
  dotnet workload install maui-android --skip-manifest-update --download-to-cache "$cache" --disable-parallel
  find "$cache" -type f -name '*.nupkg' -print0 | xargs -0 -r dotnet nuget verify --all
  python3 - "$cache" <<'PY'
import pathlib,sys,zipfile,xml.etree.ElementTree as E
root=pathlib.Path(sys.argv[1])
for p in root.glob('*.nupkg'):
    if p.is_symlink(): continue
    with zipfile.ZipFile(p) as z:
        r=E.fromstring(z.read(next(n for n in z.namelist() if n.endswith('.nuspec'))))
        m=next(e for e in r if e.tag.split('}')[-1]=='metadata')
        d={e.tag.split('}')[-1]:e.text for e in m}
        alias=root/(d['id']+'.'+d['version']+'.nupkg')
        if alias!=p and not alias.exists(): alias.symlink_to(p.name)
PY
  dotnet workload install maui-android --skip-manifest-update --from-cache "$cache" --disable-parallel
fi
if [ ! -f "$ANDROID_HOME/platforms/android-35/android.jar" ] || [ ! -x "$ANDROID_HOME/build-tools/35.0.0/aapt2" ] || [ ! -x "$ANDROID_HOME/platform-tools/adb" ]; then
  echo 'Android SDK packages missing. Review and accept licenses with sdkmanager --licenses first.' >&2
  sdkmanager --sdk_root="$ANDROID_HOME" 'platform-tools' 'platforms;android-35' 'build-tools;35.0.0'
fi
bash "$repo/tools/cloud/doctor.sh"

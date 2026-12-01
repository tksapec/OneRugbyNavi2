#!/usr/bin/env bash
set -euo pipefail
repo=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
source "$repo/tools/cloud/env.sh"
[ "$(uname -m)" = x86_64 ] || { echo 'Only Linux x86_64 is supported.' >&2; exit 1; }
for cmd in curl python3 tar; do command -v "$cmd" >/dev/null || { echo "Missing prerequisite: $cmd" >&2; exit 1; }; done
mkdir -p "$CLOUD_TOOLING_ROOT" "$CLOUD_TOOLING_ROOT/dotnet11-home" "$CLOUD_TOOLING_ROOT/nuget11"

sdk_root="$CLOUD_TOOLING_ROOT/dotnet11"
sdk_archive="$CLOUD_TOOLING_ROOT/dotnet-sdk-11.0.100-linux-x64.tar.gz"
sdk_sha512='1bec9cca2ec689b1e80245b84f2b53c9441d1aa6daccf2ceb27490768bffa95954fa585bd275def31069d874d543d9ba9e6591fe9ade2dbd9f34ec5c0fd0050c'
if [ ! -x "$sdk_root/dotnet" ]; then
  [ ! -e "$sdk_root" ] || [ -z "$(ls -A "$sdk_root")" ] || { echo "Existing incomplete .NET 11 directory: $sdk_root" >&2; exit 1; }
  if [ ! -f "$sdk_archive" ]; then
    tmp=$(mktemp "$CLOUD_TOOLING_ROOT/dotnet11.XXXXXXXX")
    if ! curl --fail --location --retry 2 --connect-timeout 20 --max-time 900 \
      'https://builds.dotnet.microsoft.com/dotnet/Sdk/11.0.100/dotnet-sdk-11.0.100-linux-x64.tar.gz' -o "$tmp"; then
      rm -f "$tmp"; exit 1
    fi
    mv "$tmp" "$sdk_archive"
  fi
  python3 - "$sdk_archive" "$sdk_sha512" <<'PY'
import hashlib, sys
with open(sys.argv[1], 'rb') as f:
    actual=hashlib.file_digest(f, 'sha512').hexdigest()
if actual != sys.argv[2]:
    raise SystemExit(f"SDK checksum mismatch: {actual}")
PY
  mkdir -p "$sdk_root"
  tar -xzf "$sdk_archive" -C "$sdk_root"
fi
[ "$("$sdk_root/dotnet" --version)" = 11.0.100 ] || { echo 'Installed .NET SDK must be 11.0.100.' >&2; exit 1; }

source "$repo/tools/cloud/env-maui11.sh"
cd "$repo"
[ "$(dotnet --version)" = 11.0.100 ] || { echo 'Expected .NET SDK 11.0.100 from global.json.' >&2; exit 1; }
dotnet workload config --update-mode
[ "$(dotnet workload config --update-mode)" = workload-set ] || dotnet workload config --update-mode workload-set
dotnet workload update --disable-parallel
cache="$CLOUD_TOOLING_ROOT/maui11-workload-cache-stable"
mkdir -p "$cache"
if ! dotnet workload list | grep -q '^maui-android[[:space:]]'; then
  dotnet workload install maui-android --skip-manifest-update --download-to-cache "$cache" --disable-parallel
  find "$cache" -type f -name '*.nupkg' -print0 | xargs -0 -r dotnet nuget verify --all
  python3 - "$cache" <<'PY'
import pathlib,sys,zipfile,xml.etree.ElementTree as E
root=pathlib.Path(sys.argv[1])
for p in root.rglob('*.nupkg'):
    if p.parent == root or p.is_symlink(): continue
    with zipfile.ZipFile(p) as z:
        nuspec=next(n for n in z.namelist() if n.endswith('.nuspec'))
        xml=E.fromstring(z.read(nuspec))
        metadata=next(e for e in xml if e.tag.split('}')[-1]=='metadata')
        values={e.tag.split('}')[-1]:e.text for e in metadata}
    alias=root/(values['id']+'.'+values['version']+'.nupkg')
    if not alias.exists(): alias.symlink_to(p.relative_to(root))
PY
  dotnet workload install maui-android --skip-manifest-update --from-cache "$cache" --disable-parallel
fi
dotnet workload list

if [ ! -f "$ANDROID_HOME/platforms/android-37.0/android.jar" ] ||
   [ ! -x "$ANDROID_HOME/build-tools/37.0.0/aapt2" ] ||
   [ ! -x "$ANDROID_HOME/platform-tools/adb" ]; then
  java_truststore=''
  if [ -n "${CODEX_PROXY_CERT:-}" ] && [ -f "$CODEX_PROXY_CERT" ]; then
    java_truststore=$(mktemp "$CLOUD_TOOLING_ROOT/java-proxy-cacerts.XXXXXXXX")
    cp "$JAVA_HOME/lib/security/cacerts" "$java_truststore"
    "$JAVA_HOME/bin/keytool" -importcert -noprompt -trustcacerts -alias codex-egress-ca \
      -file "$CODEX_PROXY_CERT" -keystore "$java_truststore" -storepass changeit >/dev/null
  fi
  proxy_args=$(python3 - <<'PY'
import os,urllib.parse
url=os.environ.get('HTTPS_PROXY') or os.environ.get('https_proxy') or os.environ.get('HTTP_PROXY') or os.environ.get('http_proxy')
if url:
    parsed=urllib.parse.urlsplit(url if '://' in url else 'http://'+url)
    if parsed.hostname and parsed.port:
        print(f'-Dhttps.proxyHost={parsed.hostname} -Dhttps.proxyPort={parsed.port} -Dhttp.proxyHost={parsed.hostname} -Dhttp.proxyPort={parsed.port}')
PY
)
  export JAVA_TOOL_OPTIONS="${JAVA_TOOL_OPTIONS:-} $proxy_args"
  if [ -n "$java_truststore" ]; then
    export JAVA_TOOL_OPTIONS="$JAVA_TOOL_OPTIONS -Djavax.net.ssl.trustStore=$java_truststore -Djavax.net.ssl.trustStorePassword=changeit"
  fi
  if ! sdkmanager --sdk_root="$ANDROID_HOME" --install 'platforms;android-37.0' 'build-tools;37.0.0' 'platform-tools'; then
    [ -z "$java_truststore" ] || rm -f "$java_truststore"
    echo 'Android SDK installation failed. Check accepted SDK licenses and Java proxy/CA configuration.' >&2
    exit 1
  fi
  [ -z "$java_truststore" ] || rm -f "$java_truststore"
fi
bash "$repo/tools/cloud/doctor-maui11.sh"

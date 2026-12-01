#!/usr/bin/env bash
set -uo pipefail
repo=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
source "$repo/tools/cloud/env-maui11.sh"
failed=0
check() { if ! "$@"; then echo "FAIL: $*" >&2; failed=1; fi; }
check test "$(uname -m)" = x86_64
check test -x "$DOTNET_ROOT/dotnet"
check bash -c '"$DOTNET_ROOT/dotnet" --version | grep -q "^11\.0\.100$"'
check bash -c '"$DOTNET_ROOT/dotnet" workload list | grep -Eq "^maui-android[[:space:]]+11\.0\.0/11\.0\.100([[:space:]]|$)"'
check test -x "$JAVA_HOME/bin/java"
if [ -x "$JAVA_HOME/bin/java" ]; then check bash -c '"$JAVA_HOME/bin/java" -version 2>&1 | grep -q "version \"17\."'; fi
check test -f "$ANDROID_HOME/platforms/android-37.0/android.jar"
check test -x "$ANDROID_HOME/build-tools/37.0.0/aapt2"
check test -x "$ANDROID_HOME/platform-tools/adb"
check test -x "$ANDROID_HOME/cmdline-tools/19.0/bin/sdkmanager"
if [ "$failed" -eq 0 ]; then echo 'MAUI 11 environment checks passed.'; else echo 'MAUI 11 environment incomplete; see failures above.' >&2; fi
exit "$failed"

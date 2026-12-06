#!/usr/bin/env bash
set -uo pipefail
source "$(dirname "${BASH_SOURCE[0]}")/env.sh"
failed=0
check() { if ! "$@"; then echo "FAIL: $*" >&2; failed=1; fi; }
check test "$(uname -m)" = x86_64
check test -x "$DOTNET_ROOT/dotnet"
if [ -x "$DOTNET_ROOT/dotnet" ]; then
  check bash -c 'cd "$CLOUD_TOOLING_ROOT" && "$DOTNET_ROOT/dotnet" --list-sdks | grep -q "^9\.0\.318 "'
  check bash -c 'cd "$CLOUD_TOOLING_ROOT" && "$DOTNET_ROOT/dotnet" workload list | grep -Eq "^maui-android[[:space:]]+9\.0\.0/9\.0\.100([[:space:]]|$)"'
fi
check test -x "$JAVA_HOME/bin/java"
if [ -x "$JAVA_HOME/bin/java" ]; then check bash -c '"$JAVA_HOME/bin/java" -version 2>&1 | grep -q "version \"17\."'; fi
check test -f "$ANDROID_HOME/platforms/android-35/android.jar"
check test -x "$ANDROID_HOME/build-tools/35.0.0/aapt2"
check test -x "$ANDROID_HOME/platform-tools/adb"
check test -x "$ANDROID_HOME/cmdline-tools/19.0/bin/sdkmanager"
check python3 --version
if [ "$failed" -eq 0 ]; then echo 'Environment checks passed.'; else echo 'Environment incomplete; see failures above.' >&2; fi
exit "$failed"

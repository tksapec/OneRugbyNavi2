#!/usr/bin/env bash
# Source this file in each shell. Override CLOUD_TOOLING_ROOT before sourcing.
export CLOUD_TOOLING_ROOT="${CLOUD_TOOLING_ROOT:-/workspace/tooling}"
export DOTNET_ROOT="${DOTNET_ROOT:-$CLOUD_TOOLING_ROOT/dotnet}"
export DOTNET_CLI_HOME="${DOTNET_CLI_HOME:-$CLOUD_TOOLING_ROOT/dotnet-home}"
export NUGET_PACKAGES="${NUGET_PACKAGES:-$CLOUD_TOOLING_ROOT/nuget}"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_NUGET_SIGNATURE_VERIFICATION=true
export ANDROID_HOME="${ANDROID_HOME:-$CLOUD_TOOLING_ROOT/android-sdk}"
export ANDROID_SDK_ROOT="$ANDROID_HOME"
export ANDROID_USER_HOME="${ANDROID_USER_HOME:-$CLOUD_TOOLING_ROOT/android-home}"
export JAVA_HOME="${JAVA_HOME:-$CLOUD_TOOLING_ROOT/jdk17/usr/lib/jvm/msopenjdk-17-amd64}"
export PATH="$DOTNET_ROOT:$JAVA_HOME/bin:$ANDROID_HOME/platform-tools:$ANDROID_HOME/cmdline-tools/19.0/bin:$PATH"

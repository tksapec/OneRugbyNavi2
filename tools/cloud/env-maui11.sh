#!/usr/bin/env bash
# Source after tools/cloud/env.sh, or source this file directly.
script_dir=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)
source "$script_dir/env.sh"
export DOTNET_ROOT="$CLOUD_TOOLING_ROOT/dotnet11"
export DOTNET_CLI_HOME="$CLOUD_TOOLING_ROOT/dotnet11-home"
export NUGET_PACKAGES="$CLOUD_TOOLING_ROOT/nuget11"
export JavaSdkDirectory="$JAVA_HOME"
export PATH="$DOTNET_ROOT:$PATH"

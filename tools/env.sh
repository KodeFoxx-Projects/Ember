#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
export DOTNET_ROOT="$PWD/.tools/dotnet-$(node -p "require('./versions.json').dotnet.version")"
export GODOT_APP="$PWD/.tools/godot-$(node -p "require('./versions.json').godot.version")/Godot_mono.app"
export GODOT="$GODOT_APP/Contents/MacOS/Godot"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 NUGET_PACKAGES="$PWD/.tools/nuget" DOTNET_CLI_HOME="$PWD/.tools/home"
export PATH="$DOTNET_ROOT:$PATH"

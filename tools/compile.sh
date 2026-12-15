#!/bin/bash
source "$(dirname "$0")/env.sh"
sdk_package="$EMBER_GODOT_NUPKGS/Godot.NET.Sdk.$GODOT_VERSION.nupkg"
if [[ ! -f "$sdk_package" ]]; then
    echo "Missing $sdk_package. Run bash tools/build.sh --locked." >&2
    exit 1
fi
echo "Godot SDK: $sdk_package"
dotnet build game/Ember.csproj --nologo --disable-build-servers -p:UseSharedCompilation=false

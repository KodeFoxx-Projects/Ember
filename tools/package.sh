#!/bin/bash
source "$(dirname "$0")/env.sh"
mkdir -p build/Ember.iconset
clang -fobjc-arc -framework AppKit tools/mac/icon.m -o .tools/icon
.tools/icon
node tools/mac/icon.mjs
stage="$(mktemp -d "${TMPDIR:-/private/tmp}/ember-stage-XXXXXX")"
app="$stage/Ember.app"
base="$app/Contents"
res="$base/Resources"
game="$res/Valley"
bin="$game/.godot/mono/temp/bin/Debug"
mkdir -p "$bin" "$res/dotnet/shared" "$base/MacOS"
cp tools/mac/Info.plist "$base/"
cp build/Ember.icns "$res/"
cp build/Ember.icns "$game/"
clang -Wall -O2 tools/mac/launcher.c -o "$base/MacOS/Ember"
ditto "$GODOT_APP" "$res/Godot_mono.app"
cp -R "$DOTNET_ROOT"/{dotnet,host,LICENSE.txt,ThirdPartyNotices.txt} "$res/dotnet/"
cp -R "$DOTNET_ROOT/shared/Microsoft.NETCore.App" "$res/dotnet/shared/"
node tools/desktop-data.mjs "$game"
cp -R game/{Shaders,Source,Valley.tscn,Ember.csproj,project.godot} "$game/"
cp game/.godot/mono/temp/bin/Debug/*.{json,dll} "$bin/"
codesign --sign - --timestamp=none "$app"
codesign --verify "$app"
if [[ -d build/Ember.app ]]; then mv build/Ember.app "$stage/Previous.app"; fi
mv "$app" build/
du -sh build/Ember.app

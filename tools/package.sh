#!/bin/bash
source "$(dirname "$0")/env.sh"
node tools/icons.mjs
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
# A runner may use a newer OS than the player. Keep LC_BUILD_VERSION
# at the advertised deployment target, independent of the runner's SDK.
minimum="$(plutil -extract LSMinimumSystemVersion raw "$base/Info.plist")"
clang -arch arm64 -mmacosx-version-min="$minimum" -Wall -O2 tools/mac/launcher.c -o "$base/MacOS/Ember"
# execv makes the nested application the running app in the Dock and Cmd-Tab.
# Verify upstream first. Brand and sign only the staged copy of the engine.
runtime="$res/Godot_mono.app"
codesign --verify --strict --deep --all-architectures "$GODOT_APP"
ditto "$GODOT_APP" "$runtime"
info="$runtime/Contents/Info.plist"
plutil -replace CFBundleIdentifier -string be.ember.foxvalley.runtime "$info"
plutil -replace CFBundleName -string Ember "$info"
for key in CFBundleVersion CFBundleShortVersionString; do
    plutil -replace "$key" -string "$(plutil -extract "$key" raw "$base/Info.plist")" "$info"
done
plutil -replace CFBundleDisplayName -string Ember "$info"
plutil -replace CFBundleIconFile -string Ember.icns "$info"
plutil -replace LSApplicationCategoryType -string public.app-category.adventure-games "$info"
# Keep the editor's document types and asset catalog icon out of Launch Services.
for key in CFBundleIconName CFBundleDocumentTypes UTExportedTypeDeclarations UTImportedTypeDeclarations CFBundleSignature; do
    if plutil -extract "$key" xml1 -o - "$info" >/dev/null 2>&1; then
        plutil -remove "$key" "$info"
    fi
done
# Recent Finder versions prefer the editor's compiled app icon even with a
# different CFBundleIconFile. Keep that catalogue out of the game bundle.
if [[ -f "$runtime/Contents/Resources/Assets.car" ]]; then
    mv "$runtime/Contents/Resources/Assets.car" "$stage/editor-assets.car"
fi
cp build/Ember.icns "$runtime/Contents/Resources/"
if [[ -f "$runtime/Contents/CodeResources" ]]; then
    mv "$runtime/Contents/CodeResources" "$stage/upstream-ticket"
fi
codesign --force --sign - --timestamp=none "$runtime"
codesign --verify --strict --deep "$runtime"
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

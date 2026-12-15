#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
name="Ember-Preview"
options=()
frames=.tools/reel
if [[ "${1:-}" == "--rest" || "${1:-}" == "--visits" ]]; then
    kind="${1#--}"
    if [[ "$kind" == "rest" ]]; then name="Ember-Rust"; else name="Ember-Momenten"; fi
    options=("$1")
    frames=".tools/$kind-reel"
    mkdir -p "$frames" artifacts
    "${EMBER_APP:-build/Ember.app}/Contents/MacOS/Ember" --resolution 1600x960 --audio-driver Dummy -- --capture "$PWD/$frames" "--$kind-reel" >"artifacts/$kind-reel.log" 2>&1
    grep "Ember $kind reel: 600 frames" "artifacts/$kind-reel.log"
elif [[ "${1:-}" != "--encode" ]]; then
    bash tools/preview.sh --reel
fi
# Catch stalled render windows before encoding a frozen sequence.
node -e '
const fs=require("node:fs"),hash=require("node:crypto");
const frames=new Set();
for(let i=0;i<600;i++){
 const bytes=fs.readFileSync(process.argv[1]+"/"+String(i).padStart(4,"0")+".jpg");
 frames.add(hash.createHash("sha256").update(bytes).digest("hex"));
}
if(frames.size<595)throw Error("Only "+frames.size+" distinct frames. Keep the game visible and repeat.");
' "$frames"
clang -fobjc-arc -Wno-deprecated-declarations -framework AVFoundation -framework AppKit -framework CoreMedia -framework CoreVideo tools/mac/reel.m -o .tools/make-reel
temp="$(mktemp -d .tools/reel-XXXXXX)"
.tools/make-reel "$temp/video.mov" "$temp/Ember.mp4" "${options[@]-}"
mv "$temp/Ember.mp4" "build/$name.mp4"

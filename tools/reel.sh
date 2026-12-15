#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
if [[ "${1:-}" != "--encode" ]]; then bash tools/preview.sh --reel; fi
clang -fobjc-arc -Wno-deprecated-declarations -framework AVFoundation -framework AppKit -framework CoreMedia -framework CoreVideo tools/mac/reel.m -o .tools/make-reel
temp="$(mktemp -d .tools/reel-XXXXXX)"
.tools/make-reel "$temp/video.mov" "$temp/Ember.mp4"
mv "$temp/Ember.mp4" build/Ember-Preview.mp4

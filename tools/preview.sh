#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
mkdir -p artifacts
if [[ "${1:-}" == "--reel" ]]; then
    mkdir -p .tools/reel
    build/Ember.app/Contents/MacOS/Ember --resolution 1600x960 --audio-driver Dummy -- --capture "$PWD/.tools/reel" --reel > artifacts/reel.log 2>&1
    grep 'Ember reel' artifacts/reel.log
    exit 0
fi
build/Ember.app/Contents/MacOS/Ember --verbose --resolution 1920x1152 --audio-driver Dummy -- --capture "$PWD/artifacts" "${1:-}" > artifacts/engine.log 2>&1
grep -E 'FPS |ERROR:|WARNING:|Leaked|Metal [0-9]|Ember test' artifacts/engine.log
grep -q 'Ember test: 5 worlds' artifacts/engine.log
if grep -Eq 'ERROR:|Leaked instance|WARNING:|test failed' artifacts/engine.log; then exit 1; fi
grep -q 'Ember test: adaptive coat' artifacts/engine.log
grep -q 'Ember test: caves' artifacts/engine.log
if [[ "${1:-}" == "--short" ]]; then exit 0; fi
grep -q 'Ember test: fullscreen' artifacts/engine.log
grep -q 'Ember test: autoplay returned' artifacts/engine.log
grep -q 'Ember test: arrows' artifacts/engine.log
grep -q 'Ember test: roe' artifacts/engine.log
grep -q 'Ember test: zen' artifacts/engine.log
grep -q 'Ember test: benchmark' artifacts/engine.log

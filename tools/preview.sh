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
grep -q 'Ember test: About' artifacts/engine.log
grep -q 'Ember test: 450 rest decisions' artifacts/engine.log
grep -q 'Ember test: gradual fronts' artifacts/engine.log
grep -q 'Ember test: independent needs' artifacts/engine.log
# When a window is obscured, macOS may keep the last rendered frame even if the
# simulation ticks. Never publish a gallery or benchmark from a stale viewport.
for pair in "rest-roe rest-storm" "rest-doze rest-above" "rest-stretch rest-gust"; do
    read -r first second <<< "$pair"
    if [[ ! -s "artifacts/$first.png" || ! -s "artifacts/$second.png" ]] || cmp -s "artifacts/$first.png" "artifacts/$second.png"; then
        echo "Capture stalled between $first and $second. Keep the game visible and repeat the test." >&2
        exit 1
    fi
done
if [[ "${1:-}" == "--short" ]]; then exit 0; fi
grep -q 'Ember test: fullscreen' artifacts/engine.log
grep -q 'Ember test: autoplay returned' artifacts/engine.log
grep -q 'Ember test: arrows' artifacts/engine.log
grep -q 'Ember test: roe' artifacts/engine.log
grep -q 'Ember test: zen' artifacts/engine.log
grep -q 'Ember test: benchmark' artifacts/engine.log

node -e 'const b=require("./artifacts/benchmark.json"),r=require("./game/Data/release.json"); require("node:assert")(b.build===r.tag && b.results.length===15 && b.results.every(t=>t.fps>0 && t.slowFps>0))'

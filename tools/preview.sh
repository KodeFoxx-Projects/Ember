#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
mkdir -p artifacts
app="${EMBER_APP:-build/Ember.app}/Contents/MacOS/Ember"
if [[ "${1:-}" == "--landscape-test" || "${1:-}" == "--walk-test" ]]; then
    dir="$PWD/artifacts/${1:2}"
    mkdir -p "$dir"
    if [[ "$1" == "--landscape-test" ]]; then
        "$app" --resolution 1440x864 --audio-driver Dummy -- --capture "$dir" "$1" > "$dir/engine.log" 2>&1
        grep 'Ember test: 30 cave visits, calls, snow and rain by day and night OK' "$dir/engine.log"
    else
        "$app" --resolution 1920x1152 -- --capture "$dir" "$1" --measure > "$dir/engine.log" 2>&1
        grep 'Ember walk: 300 real seconds OK' "$dir/engine.log"
        node tools/benchmark-report.mjs --current --standard "$dir"
    fi
    if grep -Eq 'ERROR:|Leaked instance|WARNING:' "$dir/engine.log"; then exit 1; fi
    exit 0
fi
if [[ "${1:-}" == "--intro-test" ]]; then
    mkdir -p artifacts/opening
    "$app" --resolution 1440x864 --audio-driver Dummy -- --capture "$PWD/artifacts/opening" --intro-test > artifacts/opening/engine.log 2>&1
    grep 'Ember test: five camera paths' artifacts/opening/engine.log
    grep 'Ember test: cold start, saved world' artifacts/opening/engine.log
    grep 'Ember test: keyboard, controller and mouse skip to fox selection OK' artifacts/opening/engine.log
    if grep -Eq 'ERROR:|Leaked instance|WARNING:' artifacts/opening/engine.log; then exit 1; fi
    exit 0
fi
if [[ "${1:-}" == "--guide-test" ]]; then
    mkdir -p artifacts/field
    "$app" --resolution 1600x960 --audio-driver Dummy -- --capture "$PWD/artifacts/field" --guide-test > artifacts/field/engine.log 2>&1
    grep 'Ember test: 32 meditation unlock patterns' artifacts/field/engine.log
    grep 'Ember test: 50 landmarks, 12 fruits' artifacts/field/engine.log
    grep 'Ember test: mine, 5 mineral' artifacts/field/engine.log
    grep 'Ember test: 70 distinct paw sounds' artifacts/field/engine.log
    grep 'Ember test: waterfalls' artifacts/field/engine.log
    grep 'Ember test: ice footsteps' artifacts/field/engine.log
    grep 'Ember test: eight crystal cave returns' artifacts/field/engine.log
    grep 'four-note echo, interruption, pause and mute OK' artifacts/field/engine.log
    grep 'two-door scent OK' artifacts/field/engine.log
    grep 'full timers, pause, resume and exercise selection OK' artifacts/field/engine.log
    grep 'nine exercise screens in NL, EN and FR OK' artifacts/field/engine.log
    grep 'follow scent on foot and quick travel to five passages OK' artifacts/field/engine.log
    if grep -Eq 'ERROR:|Leaked instance|WARNING:' artifacts/field/engine.log; then exit 1; fi
    exit 0
fi
if [[ "${1:-}" == "--reel" ]]; then
    mkdir -p .tools/reel
    "$app" --resolution 1600x960 --audio-driver Dummy -- --capture "$PWD/.tools/reel" --reel > artifacts/reel.log 2>&1
    grep 'Ember reel' artifacts/reel.log
    exit 0
fi
"$app" --verbose --resolution 1920x1152 --audio-driver Dummy -- --capture "$PWD/artifacts" "$@" > artifacts/engine.log 2>&1
grep -E 'FPS |ERROR:|WARNING:|Leaked|Metal [0-9]|Ember test' artifacts/engine.log
if grep -Eq 'ERROR:|Leaked instance|WARNING:|test failed' artifacts/engine.log; then exit 1; fi
if [[ "${1:-}" != "--benchmark-only" ]]; then
    grep -q 'Ember test: 5 worlds' artifacts/engine.log
    grep -q 'Ember test: adaptive coat' artifacts/engine.log
    grep -q 'Ember test: caves' artifacts/engine.log
    grep -q 'Ember test: About' artifacts/engine.log
    grep -q 'Ember test: 450 rest decisions' artifacts/engine.log
    grep -q 'Ember test: gradual fronts' artifacts/engine.log
    grep -q 'Ember test: all four needs modes' artifacts/engine.log
    grep -q 'Ember test: varied weather' artifacts/engine.log
    grep -q 'Ember test: independent needs' artifacts/engine.log
    # When a window is obscured, macOS may keep the last rendered frame even if the
    # simulation ticks. Never publish a gallery or benchmark from a stale viewport.
    for pair in "rest-roe rest-storm" "rest-doze rest-above" "rest-stretch rest-gust" "rest-doze rest-chin"; do
        read -r first second <<< "$pair"
        if [[ ! -s "artifacts/$first.png" || ! -s "artifacts/$second.png" ]] || cmp -s "artifacts/$first.png" "artifacts/$second.png"; then
            echo "Capture stalled between $first and $second. Keep the game visible and repeat the test." >&2
            exit 1
        fi
    done
    if [[ "${1:-}" == "--short" ]]; then exit 0; fi
    grep -q 'Ember test: autoplay returned' artifacts/engine.log
    grep -q 'Ember test: arrows' artifacts/engine.log
    grep -q 'Ember test: roe' artifacts/engine.log
    grep -q 'Ember test: zen' artifacts/engine.log
fi
grep -q 'Ember test: fullscreen' artifacts/engine.log
grep -q 'Ember test: benchmark' artifacts/engine.log
test "$(grep -c '^Ember trial ' artifacts/engine.log)" = 15
if [[ "${2:-}" == "--supersample" ]]; then
    node tools/benchmark-report.mjs --current --supersample
else
    node tools/benchmark-report.mjs --current --standard
fi

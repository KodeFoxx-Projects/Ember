#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
mkdir -p artifacts
app="${EMBER_APP:-build/Ember.app}"
# Launch the bundle like Finder. A directly spawned engine can stay behind
# Terminal even on its first frame. Do not reactivate it after a user switches.
run_ember() {
    local log="$1"
    shift
    # LaunchServices needs new output paths. Truncating a previous log can
    # make open fail with -10810 even though the app itself is valid.
    local spool result=0
    spool=$(mktemp -d "$PWD/artifacts/launch-XXXXXXXX")
    caffeinate -du open -n -W --stdout "$spool/out" --stderr "$spool/err" "$app" --args "$@" || result=$?
    if [[ ! -f "$spool/out" || ! -f "$spool/err" ]]; then
        echo "Ember did not produce both launch logs in $spool" >&2
        return 1
    fi
    cat "$spool/err" >> "$spool/out"
    mv "$spool/out" "$log"
    mv "$spool/err" "$log.stderr"
    rmdir "$spool"
    if (( result )); then return "$result"; fi
    # open -W reports LaunchServices errors, not the exit status of the game.
    # Check the current log as well as the completion markers for each route.
    if grep -E 'ERROR:|Leaked instance|WARNING:|test failed|needs to have the same texture format as the uniform' "$log"; then
        exit 1
    fi
}
if [[ "${1:-}" == "--landscape-test" || "${1:-}" == "--walk-test" ]]; then
    dir="$PWD/artifacts/${1:2}"
    mkdir -p "$dir"
    if [[ "$1" == "--landscape-test" ]]; then
        run_ember "$dir/engine.log" --resolution 1440x864 --audio-driver Dummy -- --capture "$dir" "$1"
        grep 'Ember test: 30 cave visits, calls, snow and rain by day and night OK' "$dir/engine.log"
    else
        run_ember "$dir/engine.log" --resolution 1920x1152 -- --capture "$dir" "$1" --measure
        grep 'Ember walk: 300 real seconds OK' "$dir/engine.log"
        node tools/benchmark-report.mjs --current --standard "$dir"
    fi
    exit 0
fi
if [[ "${1:-}" == "--intro-test" ]]; then
    mkdir -p artifacts/opening
    run_ember "$PWD/artifacts/opening/engine.log" --resolution 1440x864 --audio-driver Dummy -- --capture "$PWD/artifacts/opening" --intro-test
    grep 'Ember test: five camera paths' artifacts/opening/engine.log
    grep 'Ember test: cold start, saved world' artifacts/opening/engine.log
    grep 'Ember test: keyboard, controller and mouse skip to fox selection OK' artifacts/opening/engine.log
    exit 0
fi
if [[ "${1:-}" == "--city-test" ]]; then
    dir="$PWD/artifacts/city-test"
    mkdir -p "$dir"
    run_ember "$dir/engine.log" --resolution 1600x960 --audio-driver Dummy -- --capture "$dir" --city-test
    grep 'Ember test: Stadsrand, five cards' "$dir/engine.log"
    for frame in city-edge city-vista city-map city-guide; do
        test -s "$dir/$frame.png"
    done
    exit 0
fi
if [[ "${1:-}" == "--guide-test" ]]; then
    mkdir -p artifacts/field
    run_ember "$PWD/artifacts/field/engine.log" --resolution 1600x960 --audio-driver Dummy -- --capture "$PWD/artifacts/field" --guide-test
    grep 'Ember test: 32 meditation unlock patterns' artifacts/field/engine.log
    grep 'Ember test: meditation voice, phase fit' artifacts/field/engine.log
    grep 'Ember test: 50 landmarks, 12 fruits' artifacts/field/engine.log
    grep 'Ember test: mine, 5 mineral' artifacts/field/engine.log
    grep 'Ember test: 70 distinct paw sounds' artifacts/field/engine.log
    grep 'Ember test: waterfalls' artifacts/field/engine.log
    grep 'Ember test: ice footsteps' artifacts/field/engine.log
    grep 'Ember test: eight crystal cave returns' artifacts/field/engine.log
    grep 'four-note echo, interruption, pause and mute OK' artifacts/field/engine.log
    grep 'two-door scent OK' artifacts/field/engine.log
    grep 'full timers, pause, resume and exercise selection OK' artifacts/field/engine.log
    grep 'fifteen exercise screens in NL, EN and FR OK' artifacts/field/engine.log
    grep 'follow scent on foot and quick travel to five passages OK' artifacts/field/engine.log
    grep 'Ember test: Stadsrand, five cards' artifacts/field/engine.log
    exit 0
fi
if [[ "${1:-}" == "--reel" ]]; then
    mkdir -p .tools/reel
    run_ember "$PWD/artifacts/reel.log" --resolution 1600x960 --audio-driver Dummy -- --capture "$PWD/.tools/reel" --reel
    grep 'Ember reel' artifacts/reel.log
    exit 0
fi
run_ember "$PWD/artifacts/engine.log" --verbose --resolution 1920x1152 --audio-driver Dummy -- --capture "$PWD/artifacts" "$@"
grep -E 'FPS |ERROR:|WARNING:|Leaked|Metal [0-9]|Ember test' artifacts/engine.log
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
trials=3
if [[ " $* " == *" --full-benchmark "* ]]; then trials=15; fi
test "$(grep -c '^Ember trial ' artifacts/engine.log)" = "$trials"
if [[ " $* " == *" --supersample "* ]]; then
    node tools/benchmark-report.mjs --current --supersample
else
    node tools/benchmark-report.mjs --current --standard
fi

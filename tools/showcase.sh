#!/bin/bash
# Rebuild the README gallery from the Mac test and the unedited in-game reel.
set -euo pipefail
cd "$(dirname "$0")/.."
grep -q 'Ember test: adaptive coat' artifacts/engine.log
grep -q 'Ember reel: 600 frames' artifacts/reel.log
cmp game/Data/release.json build/Ember.app/Contents/Resources/Valley/Data/release.json
grep -q 'Ember rest reel: 600 frames' artifacts/rest-reel.log
grep -q 'Ember visits reel: 600 frames' artifacts/visits-reel.log
for file in .tools/visits-reel/{0000,0599}.jpg .tools/rest-reel/{0000,0599}.jpg artifacts/{spring,friends,trail,wide,map,about,rest-roe,rest-storm}.png .tools/reel/{0000,0041,0484,0599}.jpg; do
    if [[ ! -s "$file" || ! "$file" -nt game/Data/release.json ]]; then
        echo "Capture missing or predates the current build: $file" >&2
        exit 1
    fi
done
if cmp -s artifacts/rest-roe.png artifacts/rest-storm.png; then
    echo "The stills are identical. Repeat the visible capture." >&2
    exit 1
fi
mkdir -p docs/media
clang -O2 -Werror -fobjc-arc -framework Foundation -framework CoreGraphics -framework ImageIO tools/mac/teaser.m -o .tools/teaser
save_still() {
    sips -s format jpeg -s formatOptions 87 -Z "$3" "$2" --out "docs/media/$1.jpg" >/dev/null
}
save_still blossom artifacts/spring.png 1240
save_still friends artifacts/friends.png 1100
save_still guide artifacts/trail.png 1024
save_still dunes artifacts/wide.png 1100
save_still map artifacts/map.png 1060
save_still about artifacts/about.png 1140
save_still rest-roe artifacts/rest-roe.png 1100
save_still rest-storm artifacts/rest-storm.png 1100
save_still visitor .tools/reel/0484.jpg 1080
save_still valley .tools/reel/0041.jpg 1180
.tools/teaser docs/media/visitor.gif 410 4 388 15
.tools/teaser docs/media/perch.gif 410 4 451 15
.tools/teaser docs/media/rest.gif 364 6 512 14
.tools/teaser docs/media/flame.gif 363 4 175 15
.tools/teaser docs/media/valley.gif 367 4 9 14
.tools/teaser docs/media/winter.gif 346 4 304 14
.tools/teaser docs/media/rain.gif 346 4 238 15
.tools/teaser docs/media/stretch.gif 398 5 13 20 --rest
.tools/teaser docs/media/chin.gif 360 6 169 19 --rest
.tools/teaser docs/media/crystal.gif 398 5 312 25 --rest
.tools/teaser docs/media/clean.gif 350 4 22 22 --visits
.tools/teaser docs/media/nap.gif 350 6 169 19 --visits
.tools/teaser docs/media/nose.gif 350 5 312 23 --visits

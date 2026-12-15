#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
case "${1:-}" in
  "") node tools/versions.mjs update ;;
  --locked) node tools/versions.mjs install ;;
  --offline) export EMBER_OFFLINE=1; test -f versions.json && test -f web/vendor/three.module.js ;;
  *) echo "Use bash tools/build.sh [--offline | --locked]" >&2; exit 2 ;;
esac
mkdir -p game/Data build
node tools/geometry.mjs
node tools/score.mjs --ogg
node tools/web.mjs
node tools/check.mjs --ogg
bash tools/compile.sh
bash tools/package.sh

#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
case "${1:-}" in
  "") node tools/versions.mjs update ;;
  --locked) node tools/versions.mjs install ;;
  --offline) test -f versions.json && test -f web/vendor/three.module.js ;;
  *) echo "Use bash tools/build.sh [--offline | --locked]" >&2; exit 2 ;;
esac
mkdir -p game/Data build
node tools/geometry.mjs
node tools/score.mjs
node tools/web.mjs
node tools/check.mjs
bash tools/compile.sh
bash tools/package.sh

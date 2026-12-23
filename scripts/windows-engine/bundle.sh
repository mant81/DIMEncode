#!/usr/bin/env bash
# Compatibility entry point for private test ZIP builds.
set -euo pipefail
# No codec has passed the Store distribution review.
if [[ ${DIMENCODE_INTERNAL_TEST_ONLY:-} != 1 ]]; then
    echo "Store 패키징 보류 — docs/DIMEncode/codec-distribution.md 참조" >&2
    exit 1
fi
output=$(realpath -m "${1:-DIMEncode-store-internal.zip}")
test ! -e "$output" || { echo "Choose a new ZIP filename" >&2; exit 1; }
work=$(mktemp -d)
trap 'rm -rf -- "$work"' EXIT
repo=$(cd "$(dirname "$0")/../.." && pwd)
export DEPS=$(realpath -m "${2:-${DEPS:-$work/deps}}")
if [[ ! -d $DEPS/prefix ]]; then
    mkdir -p "$DEPS"
    (cd "$DEPS" && bash "$repo/native/store/deps.sh")
fi
bash "$repo/scripts/build-store.sh" "$work/DIMEncode"
(cd "$work" && zip -qr bundle.zip DIMEncode && unzip -tq bundle.zip)
cp -n "$work/bundle.zip" "$output"
sha256sum "$output"

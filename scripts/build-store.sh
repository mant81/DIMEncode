#!/usr/bin/env bash
# Internal Windows test package, never submit automatically.
set -euo pipefail
# No codec has passed the Store distribution review.
if [[ ${DIMENCODE_INTERNAL_TEST_ONLY:-} != 1 ]]; then
    echo "Store 패키징 보류 — docs/DIMEncode/codec-distribution.md 참조" >&2
    exit 1
fi
cd "$(dirname "$0")/.."
out=$(realpath -m "${1:?new output directory}")
export DEPS=$(realpath "${DEPS:?run native/store/deps.sh in a new directory first}")
mkdir "$out"
dotnet build -c Release "${@:2}"
bash scripts/test-store.sh
dotnet publish src/DIMEncode.App -c Release --no-build -o "$out"
python3 scripts/check-release.py "$out"
mkdir "$out/engine"
bash native/mp4/build.sh "$out/engine/mp4-h264.exe" "${MP4FF_ARCHIVE:-}"
bash native/store/build-codec.sh "$out/engine/mf-h264.exe"
python3 native/store/notices.py "$DEPS" "$out" "${MINGW_DOC:-/usr/share/doc}"
cp "${GO_NOTICE:-$(go env GOROOT)/LICENSE}" "$out/licenses/go-copyright.txt"
python3 native/store/check-engine.py "$out"
(
    cd "$out"
    find . -type f ! -name SHA256SUMS -print0 | sort -z | xargs -0 sha256sum > SHA256SUMS
    sha256sum -c SHA256SUMS
)

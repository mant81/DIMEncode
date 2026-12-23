#!/usr/bin/env bash
# Build against the pinned static archives in DEPS/prefix.
set -euo pipefail
here=$(cd "$(dirname "$0")" && pwd)
deps=${DEPS:-/workspace/deps}
export PATH="$deps/local/usr/bin:$PATH"
"${CXX:-x86_64-w64-mingw32-g++}" -std=c++17 -O2 -Wall -Wextra -municode -static \
    -I"$deps/prefix/include" -L"$deps/prefix/lib" "$here/codec.cpp" \
    -lvmaf -lmfreadwrite -lmfplat -lmfuuid -lole32 -luuid -lpthread \
    -o "${1:-mf-h264.exe}"

#!/usr/bin/env bash
set -euo pipefail
here=$(cd "$(dirname "$0")" && pwd)
out=$(realpath -m "${1:?output mp4-h264.exe}")
tmp=$(mktemp -d)
trap 'rm -rf -- "$tmp"' EXIT
archive=${2:-$tmp/mp4ff.tar.gz}
rev=5d6ee75964a92673a580175e08194656caad2f6c
if [[ ! -f $archive ]]; then
    curl -fsSL "https://codeload.github.com/Eyevinn/mp4ff/tar.gz/$rev" -o "$tmp/mp4ff.tar.gz"
    archive=$tmp/mp4ff.tar.gz
fi
echo "6fc26baadfbb9998b1ba16850de07ac4554436a419ba8c5eeac27f7813d8c6d6  $archive" | sha256sum -c -
tar xzf "$archive" -C "$tmp" --strip-components=1
cd "$tmp"
mkdir cmd/dimmux
cp "$here"/*.go cmd/dimmux/
export CGO_ENABLED=0 GOTOOLCHAIN=local GOPROXY=off GOWORK=off
go test -buildvcs=false ./cmd/dimmux
GOARCH=amd64 GOOS=windows go build -buildvcs=false -trimpath -o "$out" ./cmd/dimmux
cp LICENSE "$(dirname "$out")/mp4ff-LICENSE"

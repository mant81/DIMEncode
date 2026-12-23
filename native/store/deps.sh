#!/usr/bin/env bash
# Run in a fresh directory. The lock is shared with the historical engine.
set -euo pipefail
recipe=$(cd "$(dirname "$0")/../../scripts/windows-engine" && pwd)
while read -r digest name url; do
    case "$name" in vmaf) ;; *) continue;; esac
    test -f "$name.tar.gz" || curl -fsSL "$url" -o "$name.tar.gz"
    echo "$digest  $name.tar.gz" | sha256sum -c -
    mkdir "$name"
    tar xf "$name.tar.gz" --strip-components=1 -C "$name"
done < "$recipe/sources.lock"
cp "$recipe/cross.ini" .
bash "$recipe/build-vmaf"

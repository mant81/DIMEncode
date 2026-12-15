#!/usr/bin/env bash
# Run in a new build directory. An optional directory supplies the exact offline archives.
set -euo pipefail
recipe=$(cd "$(dirname "$0")" && pwd)
[[ "$PWD" != *" "* ]] || { echo "Use a path without spaces" >&2; exit 1; }
for tool in xxd nasm cmake ninja meson pkg-config x86_64-w64-mingw32-{gcc,g++,windres}; do
    command -v "$tool" >/dev/null
done
while read -r digest name url; do
    archive=$name.tar.gz
    if [[ ! -f $archive ]]; then
        if [[ $# -gt 0 ]]; then
            cp "$1/$archive" "$archive"
        else
            curl --proto '=https' --proto-redir '=https' -fsSL "$url" -o "$archive.part"
            mv "$archive.part" "$archive"
        fi
    fi
    echo "$digest  $archive" | sha256sum -c -
    mkdir "$name"
    tar xf "$archive" --strip-components=1 -C "$name"
done < "$recipe/sources.lock"
cp "$recipe/cross.ini" .
for component in svt dav1d vmaf ffmpeg; do
    bash "$recipe/build-$component"
done

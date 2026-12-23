#!/usr/bin/env bash
# Linux contract tests for the managed Store engine. No real media is decoded.
set -euo pipefail
cd "$(dirname "$0")/.."
exe=tests/DIMEncode.Tests/bin/Release/net481/DIMEncode.Tests.exe
work=$(mktemp -d)
trap 'rm -rf -- "$work"' EXIT
export TRACE="$work/attempts"
export TMPDIR="$work/temp"
mkdir "$TMPDIR"
printf '%1024s' input > "$work/input.mp4"
printf 'unsupported' > "$work/unsupported.mp4"

cat > "$work/mp4-h264" <<'SH'
#!/bin/sh
set -eu
case "$1" in
    probe)
        test "$#" = 2
        case "$(cat "$2")" in
            *input) echo "120 1000000" ;;
            unsupported) exit 14 ;;
            *) exit 4 ;;
        esac ;;
    mux)
        test "$#" = 4 && test -s "$2" && test -s "$3" && test ! -e "$4" || exit 7
        case "$4" in *.partial.mp4) ;; *) exit 64 ;; esac
        echo mux >> "$TRACE"
        # Tag the copied video so quality must read the muxed result.
        printf 'muxed:%s' "$(cat "$3")" > "$4"
        if [ "$SCENARIO" = mux_error ]; then exit 11; fi ;;
    *) exit 64 ;;
esac
SH
cat > "$work/mf-h264" <<'SH'
#!/bin/sh
set -eu
test -s "$2"
case "$1" in
    encode)
        test "$#" = 4
        case "$3" in *.partial.mp4) exit 64 ;; *.mp4) ;; *) exit 64 ;; esac
        printf '%s\n' "$4" >> "$TRACE"
        printf '%s' "$4" > "$3" ;;
    quality)
        test "$#" = 3
        case "$3" in *.partial.mp4) ;; *) exit 64 ;; esac
        case "$(cat "$3")" in muxed:*) ;; *) exit 64 ;; esac
        echo quality >> "$TRACE"
        case "$SCENARIO" in
            malformed) echo '120 INVALID 0.999 94 0.97' ;;
            nan) echo '120 NaN 0.999 94 0.97' ;;
            truncated) echo '120 98 0.999 94' ;;
            mismatch) echo '119 98 0.999 94 0.97' ;;
            low) echo '120 96 0.999 94 0.97' ;;
            retry)
                if [ "$(cat "$3")" = muxed:550000 ]; then
                    echo '120 98 0.999 84 0.97'
                else
                    echo '120 98 0.999 94 0.97'
                fi ;;
            success) echo '120 98 0.999 94 0.97' ;;
            *) exit 64 ;;
        esac ;;
    *) exit 64 ;;
esac
SH
chmod +x "$work/mp4-h264" "$work/mf-h264"

run_case() {
    export SCENARIO=$1
    : > "$TRACE"
    # Each invocation begins with a separate cancellation at validation.
    local args=("$work" "$work/input.mp4" "$work/unsupported.mp4")
    if [[ -n ${3:-} ]]; then args+=("$3"); fi
    mono "$exe" "${args[@]}"
    local actual
    actual=$(paste -sd, "$TRACE")
    if [[ $actual != "550000,$2" ]]; then
        echo "FAIL $1 expected trace 550000,$2 got $actual" >&2
        exit 1
    fi
    test -z "$(find "$TMPDIR" -name '.dimencode-*' -print -quit)"
    echo "PASS Store contract $1"
}
first=550000,mux,quality
second=750000,mux,quality
third=900000,mux,quality
run_case success "$first"
run_case retry "$first,$second"
run_case low "$first,$second,$third" E009
run_case malformed "$first" E008
run_case nan "$first" E008
run_case truncated "$first" E008
run_case mismatch "$first" E010
run_case mux_error 550000,mux E011

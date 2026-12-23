#!/usr/bin/env bash
# Run from the repo root after Wine initialization. Paths must be visible on Wine's Z: drive.
set -euo pipefail
export WINELOADER=${WINELOADER:-wine64}
export WINEDEBUG=-all
export DIM_ENGINE="$(realpath "$1")/engine"
shift
test -f "$DIM_ENGINE/mf-h264.exe"
test -f "$DIM_ENGINE/mp4-h264.exe"
unset TMPDIR
shim=$(mktemp -d)
trap 'unlink "$shim/mf-h264"; unlink "$shim/mp4-h264"; rmdir "$shim"' EXIT
cat > "$shim/mf-h264" <<'PY'
#!/usr/bin/env python3
import os
from pathlib import Path
import sys

os.environ.pop("TMPDIR", None)
program = Path(os.environ["DIM_ENGINE"]) / (Path(sys.argv[0]).name + ".exe")
args = ["Z:" + arg.replace("/", "\\") if arg.startswith("/") else arg for arg in sys.argv[1:]]
os.execvp(os.environ["WINELOADER"], ["wine64", str(program), *args])
PY
chmod +x "$shim/mf-h264"
ln -s mf-h264 "$shim/mp4-h264"
mono tests/DIMEncode.Tests/bin/Release/net481/DIMEncode.Tests.exe "$shim" "$@"

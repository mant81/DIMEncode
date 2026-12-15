#!/usr/bin/env bash
# Run from the repo root after Wine initialization. Paths must be visible on Wine's Z: drive.
set -euo pipefail
export WINELOADER=${WINELOADER:-wine64}
export WINEDEBUG=-all
export DIM_ENGINE="$(realpath "$1")/engine"
shift
test -f "$DIM_ENGINE/ffmpeg.exe"
test -f "$DIM_ENGINE/ffprobe.exe"
shim=$(mktemp -d)
trap 'unlink "$shim/ffmpeg"; unlink "$shim/ffprobe"; rmdir "$shim"' EXIT
cat > "$shim/ffmpeg" <<'PY'
#!/usr/bin/env python3
import os
from pathlib import Path
import sys

os.environ.pop("TMPDIR", None)
program = Path(os.environ["DIM_ENGINE"]) / (Path(sys.argv[0]).name + ".exe")
args = ["Z:" + arg.replace("/", "\\") if arg.startswith("/") else arg for arg in sys.argv[1:]]
os.execvp(os.environ["WINELOADER"], ["wine64", str(program), *args])
PY
chmod +x "$shim/ffmpeg"
ln -s ffmpeg "$shim/ffprobe"
dotnet run --no-build -c Release --project tests/DIMEncode.Tests -- "$shim" "$@"

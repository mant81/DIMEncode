"""Check the framework-dependent app package before adding any local engine."""
import hashlib
import json
from pathlib import Path
import sys

root = Path(sys.argv[1] if len(sys.argv) > 1 else "publish")
projects = {"DIMEncode", "DIMEncode.Core", "DIMEncode.Engine"}
notices = {
    "LICENSE": hashlib.sha256((Path(__file__).resolve().parents[1] / "LICENSE").read_bytes()).hexdigest(),
    "licenses/DotNet-LICENSE.txt": "d7a68596ab69b06f51ca278a6545148e4269a9381c26d597c13df5d88e08cf5b",
    "licenses/DotNet-ThirdPartyNotices.txt": "30223b42688d7bd349b4dcf0008ee14b4f2364a6a7fc504ee2e4276f873c7e20",
}
required = {"DIMEncode.exe", "DIMEncode.deps.json", "DIMEncode.runtimeconfig.json",
            *notices, *(name + ".dll" for name in projects)}
allowed = required | {name + ".pdb" for name in projects}
files = set()
for item in root.rglob("*"):
    if item.is_symlink():
        sys.exit(f"Link in package: {item}")
    if item.is_file():
        files.add(item.relative_to(root).as_posix())
if required - files or files - allowed:
    sys.exit(f"Missing: {required-files}, unreviewed: {files-allowed}")
for name, digest in notices.items():
    if hashlib.sha256((root / name).read_bytes()).hexdigest() != digest:
        sys.exit(f"Notice changed: {name}")
deps = json.loads((root / "DIMEncode.deps.json").read_bytes())
for key, entry in deps["libraries"].items():
    if entry["type"] != "project" or key.split("/")[0] not in projects:
        sys.exit(f"Unreviewed dependency: {key}")
print("PASS app-only file list, project dependencies MIT license and .NET notices")

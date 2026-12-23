"""Check the .NET Framework 4.8.1 application before adding an engine."""
from pathlib import Path
import sys
import xml.etree.ElementTree as ET

root = Path(sys.argv[1] if len(sys.argv) > 1 else "publish-net481")
assemblies = {"DIMEncode.exe", "DIMEncode.Core.dll", "DIMEncode.Engine.dll"}
required = assemblies | {"DIMEncode.exe.config", "LICENSE"}
allowed = required | {Path(name).stem + ".pdb" for name in assemblies}
files = set()
for item in root.rglob("*"):
    if item.is_symlink():
        sys.exit(f"Link in package: {item}")
    if item.is_file():
        files.add(item.relative_to(root).as_posix())
if required - files or files - allowed:
    sys.exit(f"Missing: {required-files}, unreviewed: {files-allowed}")
if (root / "LICENSE").read_bytes() != (Path(__file__).resolve().parents[1] / "LICENSE").read_bytes():
    sys.exit("MIT notice changed")
framework = ".NETFramework,Version=v4.8.1"
runtime = ET.parse(root / "DIMEncode.exe.config").find("./startup/supportedRuntime")
if runtime is None or runtime.get("version") != "v4.0" or runtime.get("sku") != framework:
    sys.exit("Expected .NET Framework 4.8.1 startup configuration")
for name in assemblies:
    data = (root / name).read_bytes()
    pe = int.from_bytes(data[60:64], "little")
    if data[pe:pe+6] != b"PE\0\0\x64\x86" or framework.encode() not in data:
        sys.exit(f"Expected x64 net481 assembly: {name}")
print("PASS app-only file list, x64 .NET Framework 4.8.1 and MIT license")

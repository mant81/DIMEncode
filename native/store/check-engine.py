"""Reject stale codec bundles when assembling the internal MF build."""
from pathlib import Path
import hashlib
import sys

root = Path(sys.argv[1])
engine = root / "engine"
if {item.name for item in engine.iterdir()} != {"mp4-h264.exe", "mf-h264.exe"}:
    sys.exit("Unexpected engine inventory")
for file in root.rglob("*"):
    if file.is_symlink():
        sys.exit(f"Unexpected link: {file}")
    if file.suffix.lower() not in {".exe", ".dll"}:
        continue
    binary = file.read_bytes().lower()
    for marker in (b"svt_av1_enc_", b"svt-av1", b"mfcreatesinkwriterfromurl", b"dav1d_open", b"avcodec_open2"):
        if marker in binary:
            sys.exit(f"Unexpected codec {marker!r} in {file}")
    if file.name == "mf-h264.exe":
        for symbol in (b"mfcreatesourcereaderfromurl",):
            if symbol not in binary:
                sys.exit(f"Missing Media Foundation import {symbol!r}")
# Independent of the package's own SHA256SUMS, which is generated after staging.
manifest = Path(__file__).with_name("notices.sha256")
expected = {}
for line in manifest.read_text(encoding="utf-8").splitlines():
    digest, relative = line.split("  ", 1)
    expected[relative] = digest
actual = {"LICENSE"} | {
    item.relative_to(root).as_posix()
    for item in (root / "licenses").rglob("*") if item.is_file()
}
if not expected or actual != set(expected):
    sys.exit(f"Unexpected notice inventory: {sorted(actual ^ set(expected))}")
for relative, digest in expected.items():
    notice = root / relative
    if not notice.is_file() or hashlib.sha256(notice.read_bytes()).hexdigest() != digest:
        sys.exit(f"Missing or altered notice: {relative}")
repo = Path(__file__).resolve().parents[2]
supplement = "h264-notices-supplement.txt"
for original in (repo / "docs/DIMEncode" / supplement, repo / "native/store/NOTICE.txt"):
    packaged = root / "licenses" / original.name
    if not packaged.is_file() or packaged.read_bytes() != original.read_bytes():
        sys.exit(f"Missing or altered notice: {original.name}")
    text = packaged.read_text(encoding="utf-8")
    for holder in ("Taichi Nakashima", "Jean-François Bustarret", "Stephen Mathieson", "The Go Authors"):
        if holder not in text:
            sys.exit(f"Missing attribution: {holder}")
print("PASS engine inventory, Media Foundation imports and license files")

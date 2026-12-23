"""Verify an extracted internal Windows package. Run with Python 3.11+."""
from pathlib import Path
import hashlib
import notices
import subprocess
import sys

root = Path(sys.argv[1]).resolve()
expected = {}
for line in (root / "SHA256SUMS").read_text().splitlines():
    sha, name = line.split("  ", 1)
    expected[name] = sha
required = {"THIRD-PARTY-NOTICES.txt", "DIMEncode.exe", "LICENSE", "engine/ffmpeg.exe", "engine/ffprobe.exe",
            "sources/build.sh", "sources/sources.lock", "licenses/ffmpeg-COPYING.GPLv3",
            "licenses/ffmpeg-COPYING.LGPLv3", "licenses/svt-PATENTS.md",
            "licenses/vmaf-LICENSE", "licenses/dav1d-COPYING"}
if not required <= expected.keys():
    sys.exit(f"Incomplete manifest: {required - expected.keys()}")
actual = {}
for path in root.rglob("*"):
    if path.is_symlink():
        sys.exit(f"Unexpected symlink: {path}")
    if path.is_file() and path != root / "SHA256SUMS":
        with path.open("rb") as file:
            actual[path.relative_to(root).as_posix()] = hashlib.file_digest(file, "sha256").hexdigest()
if expected != actual:
    sys.exit("Package file inventory or checksum mismatch")
print("PASS package checksums (integrity only)")

notices.check(root)

for tool in ["ffmpeg", "ffprobe"]:
    program = root / "engine" / (tool + ".exe")

    def output(option):
        launcher = sys.argv[2:3]
        return subprocess.check_output([*launcher, str(program), "-hide_banner", option],
                                       encoding="utf-8", timeout=30)

    flags = output("-version").split()
    if any(x in flags for x in ["--enable-gpl", "--enable-nonfree", "--enable-network"]):
        sys.exit(f"Unexpected build flags in {tool}")
    for flag in ["--disable-network", "--enable-version3", "--enable-libsvtav1",
                 "--enable-libvmaf", "--enable-libdav1d"]:
        if flag not in flags:
            sys.exit(f"{tool} missing {flag}")
    if "Lesser General Public License" not in output("-L"):
        sys.exit(f"Unexpected license in {tool}")
    if tool == "ffmpeg":
        for option, required in [("-encoders", ["libsvtav1"]), ("-filters", ["libvmaf"]),
                                 ("-decoders", ["libdav1d", "h264", "aac", "mpeg4"])]:
            names = {row.split()[1] for row in output(option).splitlines() if len(row.split()) >= 2}
            if not set(required) <= names:
                sys.exit(f"{option} missing {set(required) - names}")
    print(f"PASS {tool} configuration")

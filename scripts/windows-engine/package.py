"""Assemble an internal test bundle only, without changing the release allowlist."""
import hashlib
import notices
import re
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

recipe = Path(__file__).resolve().parent
repo = recipe.parents[1]
if len(sys.argv) != 4:
    sys.exit("usage: package.py BUILD_DIRECTORY APP_PUBLISH NEW_OUTPUT_DIRECTORY")
build, app, target = map(lambda x: Path(x).resolve(), sys.argv[1:])
if target.exists():
    sys.exit("Choose a new output directory")
subprocess.run([sys.executable, repo / "scripts/check-release.py", app], check=True)


def digest(path):
    with path.open("rb") as src:
        return hashlib.file_digest(src, "sha256").hexdigest()


def assemble(root):
    shutil.copytree(app, root)
    sources = root / "sources"
    sources.mkdir()
    for line in (recipe / "sources.lock").read_text().splitlines():
        expected, name, _ = line.split()
        archive = build / (name + ".tar.gz")
        if digest(archive) != expected:
            sys.exit(f"Wrong source archive: {archive}")
        shutil.copyfile(archive, sources / archive.name)
    for name in ["sources.lock", "cross.ini", "build.sh", "build-svt", "build-vmaf", "build-dav1d", "build-ffmpeg"]:
        shutil.copyfile(recipe / name, sources / name)

    (root / "licenses").mkdir()
    for notice in ["ffmpeg/LICENSE.md", "ffmpeg/COPYING.LGPLv3", "ffmpeg/COPYING.GPLv3",
                   "svt/LICENSE.md", "svt/LICENSE-BSD2.md", "svt/PATENTS.md",
                   "svt/third_party/fastfeat/LICENSE", "svt/third_party/safestringlib/LICENSE",
                   "vmaf/LICENSE", "dav1d/COPYING", "dav1d/doc/PATENTS"]:
        shutil.copyfile(build / notice, root / "licenses" / notice.replace("/", "-"))

    svm = (build / "vmaf/libvmaf/src/svm.h").read_text().split("*/", 1)[0]
    if "Chih-Jen Lin" not in svm:
        sys.exit("Review libsvm notices")
    (root / "licenses/libsvm.txt").write_text(svm.removeprefix("/**").strip() + "\n")

    for package in ["mingw-w64-common", "gcc-mingw-w64-base"]:
        notice = Path("usr/share/doc") / package / "copyright"
        local = build / "local" / notice
        shutil.copyfile(local if local.exists() else Path("/") / notice,
                        root / "licenses" / (package + "-copyright.txt"))

    engine = root / "engine"
    engine.mkdir()
    ff = build / "ffmpeg-build"
    flags = (ff / "config.h").read_text().splitlines()
    for key, value in {"GPL": 0, "NONFREE": 0, "NETWORK": 0, "VERSION3": 1,
                       "LIBSVTAV1": 1, "LIBVMAF": 1, "LIBDAV1D": 1}.items():
        if f"#define CONFIG_{key} {value}" not in flags:
            sys.exit(f"Unexpected FFmpeg setting: {key}")
    # MPEG-4 Part 2 selects H.263 internally. The app only accepts the documented inputs.
    components = (ff / "config_components.h").read_text()
    for kind, names in {
        "DECODER": {"H263", "H264", "MPEG4", "AAC", "LIBDAV1D"},
        "ENCODER": {"WRAPPED_AVFRAME", "PCM_S16LE", "LIBSVTAV1"},
        "PROTOCOL": {"FILE", "PIPE"},
        "DEMUXER": {"MOV"},
        "MUXER": {"MOV", "MP4", "NULL"},
    }.items():
        active = set(re.findall(rf"^#define CONFIG_(\w+)_{kind} 1$", components, re.M))
        if active != names:
            sys.exit(f"Unexpected {kind} configuration: {active ^ names}")
    for name in ["config.h", "config_components.h"]:
        shutil.copyfile(ff / name, sources / name)
    for program in ["ffmpeg.exe", "ffprobe.exe"]:
        binary = ff / program
        data = binary.read_bytes()
        if program == "ffmpeg.exe" and (build / "vmaf/model/vmaf_v0.6.1.json").read_bytes() not in data:
            sys.exit("Default VMAF model missing from ffmpeg.exe. Rebuild VMAF with xxd.")
        if not data.startswith(b"MZ") or any(opt in data for opt in
                [b"--enable-gpl", b"--enable-nonfree", b"--enable-network"]):
            sys.exit(f"Unexpected binary: {binary}")
        shutil.copyfile(binary, engine / program)
    shutil.copyfile(recipe / "INTERNAL.txt", root / "INTERNAL.txt")
    shutil.copyfile(recipe / "THIRD-PARTY-NOTICES.txt", root / "THIRD-PARTY-NOTICES.txt")
    notices.check(root)
    with (root / "SHA256SUMS").open("w", newline="\n") as manifest:
        for path in sorted(root.rglob("*")):
            if path.is_file() and path.name != "SHA256SUMS":
                print(digest(path), path.relative_to(root).as_posix(), sep="  ", file=manifest)


with tempfile.TemporaryDirectory(dir=target.parent) as temp:
    bundle = Path(temp) / "bundle"
    assemble(bundle)
    bundle.rename(target)
print(f"Internal build only: {target}")

"""Compare packaged notices to the exact pinned upstream archives without extraction."""
import hashlib
import sys
import tarfile
from pathlib import Path

RECIPE = Path(__file__).resolve().parent
FILES = {
    "ffmpeg": ["LICENSE.md", "COPYING.LGPLv3", "COPYING.GPLv3"],
    "svt": ["LICENSE.md", "LICENSE-BSD2.md", "PATENTS.md",
            "third_party/fastfeat/LICENSE", "third_party/safestringlib/LICENSE"],
    "dav1d": ["COPYING", "doc/PATENTS"],
    "vmaf": ["LICENSE", "libvmaf/src/svm.h"],
}


def check(root):
    sources = root / "sources"
    lock = (RECIPE / "sources.lock").read_bytes()
    if (sources / "sources.lock").read_bytes() != lock:
        sys.exit("Unexpected source lock")
    seen = set()
    for line in lock.decode().splitlines():
        expected, project, _ = line.split()
        seen.add(project)
        archive = sources / (project + ".tar.gz")
        with archive.open("rb") as stream:
            if hashlib.file_digest(stream, "sha256").hexdigest() != expected:
                sys.exit(f"Source mismatch: {project}")
        with tarfile.open(archive, "r:gz") as tar:
            prefix = tar.next().name.split("/")[0]
            for name in FILES[project]:
                member = tar.getmember(prefix + "/" + name)
                data = tar.extractfile(member).read()
                filename = project + "-" + name.replace("/", "-")
                if name == "libvmaf/src/svm.h":
                    data = data.split(b"*/", 1)[0].removeprefix(b"/**").strip() + b"\n"
                    filename = "libsvm.txt"
                notice = root / "licenses" / filename
                if not notice.is_file() or notice.read_bytes() != data:
                    sys.exit(f"Missing or altered notice: {filename}")
    if seen != set(FILES):
        sys.exit("Incomplete source inventory")
    for name in ["mingw-w64-common", "gcc-mingw-w64-base"]:
        if not (root / "licenses" / (name + "-copyright.txt")).read_bytes().strip():
            sys.exit(f"Empty toolchain notice: {name}")
    if (root / "LICENSE").read_bytes() != (RECIPE.parents[1] / "LICENSE").read_bytes():
        sys.exit("Unexpected DIMEncode license")
    print("PASS source hashes, upstream notices, toolchain notice presence and MIT license")


if __name__ == "__main__":
    check(Path(sys.argv[1]))

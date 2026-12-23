"""Build internal test notices from the exact pinned engine sources."""
from pathlib import Path
import hashlib
import sys
import tarfile
import shutil

root = Path(__file__).resolve().parents[2]
deps, app, doc = map(Path, sys.argv[1:])
dest = app / "licenses"
dest.mkdir()
files = {"vmaf": ["LICENSE", "libvmaf/src/svm.h"]}
for line in (root / "scripts/windows-engine/sources.lock").read_text().splitlines():
    digest, name, url = line.split()
    if name not in files:
        continue
    source = deps / (name + ".tar.gz")
    if hashlib.sha256(source.read_bytes()).hexdigest() != digest:
        sys.exit("Unexpected source: " + name)
    with tarfile.open(source) as archive:
        prefix = archive.next().name.split("/")[0]
        for path in files.pop(name):
            data = archive.extractfile(prefix + "/" + path).read()
            target = name + "-" + path.replace("/", "-")
            if path.endswith("svm.h"):
                data = data.split(b"*/", 1)[0] + b"*/\n"
                target = "libsvm.txt"
            (dest / target).write_bytes(data)
if files:
    sys.exit("Incomplete source lock")
shutil.copyfile(root / "docs/DIMEncode/vmaf-notices-draft.txt", dest / "vmaf-additional.txt")
for name in ["mingw-w64-common", "gcc-mingw-w64-base"]:
    shutil.copyfile(doc / name / "copyright", dest / (name + ".txt"))
shutil.move(app / "engine/mp4ff-LICENSE", dest / "mp4ff-LICENSE.txt")
shutil.copyfile(root / "native/store/NOTICE.txt", dest / "NOTICE.txt")
supplement = "h264-notices-supplement.txt"
shutil.copyfile(root / "docs/DIMEncode" / supplement, dest / supplement)

"""Compile the project encoder, then independently decode its MP4 output."""
import json
from pathlib import Path
import random
import subprocess
import tempfile

root = Path(__file__).resolve().parents[1]
with tempfile.TemporaryDirectory() as folder:
    work = Path(folder)
    driver = work / "encoder"
    subprocess.run(["c++", "-std=c++17", str(root / "native/avc/test-driver.cpp"),
                    "-o", driver], check=True)
    # Cropped macroblocks, frame_num wrap, repeated IDR, mixed PCM and DC,
    # and emulation prevention inside PCM data.
    w, h = 66, 70
    random_bytes = random.Random(123).randbytes(w * h * 3 // 2)
    # A 16-pixel pan exercises nonzero vectors and predictor boundaries.
    def pan(frame, distance):
        return b"".join(frame[y*w + distance:(y+1)*w] + frame[y*w:y*w + distance]
                        for y in range(h * 3 // 2))
    frames = []
    for i in range(125):
        if 8 <= i % 40 < 16:
            frames.append(pan(random_bytes, 16))
        elif i % 40 < 20:
            frames.append(random_bytes)
        else:
            frames.append(bytes([128]) * len(random_bytes))
    (work / "input").write_bytes(b"".join(frames))
    video = work / "result.mp4"
    subprocess.run([driver, str(w), str(h), "30000", "1001", "900000",
                    work / "input", video], check=True)
    stream = json.loads(subprocess.check_output([
        "ffprobe", "-v", "error", "-show_streams", "-of", "json", video]))["streams"][0]
    assert (stream["profile"], stream["width"], stream["height"], stream["avg_frame_rate"],
            stream["nb_frames"]) == ("Constrained Baseline", w, h, "30000/1001", "125")
    decoded = subprocess.check_output(["ffmpeg", "-v", "error", "-xerror", "-i", video,
                                       "-pix_fmt", "nv12", "-f", "rawvideo", "-"])
    assert decoded == b"".join(frames)
    assert video.stat().st_size < len(decoded) // 4
    print(f"PASS 125 frames, decoded bytes {len(decoded)}, MP4 bytes {video.stat().st_size}")

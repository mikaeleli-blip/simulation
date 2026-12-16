"""Turns the generator's raw RGB output into JPGs for Unity (keeps each file small enough for git)."""
import sys, os
import numpy as np
from PIL import Image

out = sys.argv[1] if len(sys.argv) > 1 else "out"
W, H = 8192, 4096
for name, q in (("albedo", 92), ("parchment", 90)):
    raw = os.path.join(out, name + ".rgb")
    if not os.path.exists(raw):
        continue
    a = np.fromfile(raw, dtype=np.uint8).reshape(H, W, 3)
    dst = os.path.join(out, "Textures", name + ".jpg")
    Image.fromarray(a).save(dst, quality=q, subsampling=0 if name == "albedo" else 2)
    print(dst, round(os.path.getsize(dst) / 1e6, 1), "MB")

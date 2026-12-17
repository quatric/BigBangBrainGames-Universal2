#!/usr/bin/env python3
"""Decode the textures of a Big Bang Brain Games data file to PNG (top mip level only).

Formats seen: 1 Alpha8, 5 32-bit, 10 DXT1, 11 DXT3, 12 DXT5. Unity stores rows bottom
first, so images are flipped. Pillow decodes the DXT data through a DDS wrapper.
usage: extract_textures.py <data file> <out dir>
"""

import io, os, re, struct, sys

sys.path.insert(0, os.path.dirname(__file__))
from PIL import Image
from scan_textures import scan


def dds(w, h, fourcc, data):
    hdr = struct.pack("<4s7I44x", b"DDS ", 124, 0x1007 | 0x80000, h, w, len(data), 0, 1)
    pf = struct.pack("<2I4s5I", 32, 4, fourcc, 0, 0, 0, 0, 0)
    caps = struct.pack("<5I", 0x1000, 0, 0, 0, 0)
    return hdr + pf + caps + b"\0" * (128 - len(hdr) - len(pf) - len(caps)) + data


def decode(d, t):
    w, h, fmt, p = t["w"], t["h"], t["fmt"], t["data"]
    if fmt in (10, 11, 12):
        fourcc = {10: b"DXT1", 11: b"DXT3", 12: b"DXT5"}[fmt]
        bs = 8 if fmt == 10 else 16
        top = max(1, (w + 3) // 4) * max(1, (h + 3) // 4) * bs
        im = Image.open(io.BytesIO(dds(w, h, fourcc, d[p : p + top]))).convert("RGBA")
    elif fmt == 1:
        im = Image.frombytes("L", (w, h), d[p : p + w * h]).convert("RGBA")
    elif fmt == 5:
        raw = d[p : p + w * h * 4]
        im = Image.frombytes("RGBA", (w, h), raw, "raw", "ARGB")
    else:
        return None
    return im.transpose(Image.FLIP_TOP_BOTTOM)


def main(src, dst):
    d = open(src, "rb").read()
    os.makedirs(dst, exist_ok=True)
    seen = {}
    n = 0
    for t in scan(d):
        im = decode(d, t)
        if im is None:
            print("skip", t["name"], t["fmt"])
            continue
        base = re.sub(r"[^A-Za-z0-9_-]+", "_", t["name"]).strip("_") or "tex"
        seen[base] = seen.get(base, 0) + 1
        name = base if seen[base] == 1 else f"{base}_{seen[base]}"
        im.save(os.path.join(dst, name + ".png"))
        n += 1
    print(n, "textures ->", dst)


if __name__ == "__main__":
    main(*sys.argv[1:3])

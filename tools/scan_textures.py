#!/usr/bin/env python3
"""Find Texture2D objects in a Big Bang Brain Games (Unity 1.x) data file.

Layout (all fields big-endian unless noted; strings carry no padding):
  name:   uint32 length, bytes
  width, height, imageSize, format     4 x uint32
  6 x uint32 little-endian (mipmap related), 1 byte, imageSize again (uint32), data
usage: scan_textures.py <file>   (prints what it finds)
"""

import struct, sys, re


def scan(d):
    found = []
    i = 0
    n = len(d)
    while i < n - 64:
        ln = struct.unpack_from(">I", d, i)[0]
        if 1 <= ln <= 96 and i + 4 + ln + 49 < n:
            nm = d[i + 4 : i + 4 + ln]
            if all(32 <= c < 127 for c in nm):
                p = i + 4 + ln
                w, h, size, fmt = struct.unpack_from(">4I", d, p)
                if (
                    1 <= w <= 4096
                    and 1 <= h <= 4096
                    and (w & (w - 1)) == 0
                    and (h & (h - 1)) == 0
                    and 0 < size < n
                    and fmt < 64
                ):
                    q = p + 16 + 24
                    if d[q] in (0, 1) and struct.unpack_from(">I", d, q + 1)[0] == size:
                        found.append(
                            dict(
                                off=i,
                                name=nm.decode(),
                                w=w,
                                h=h,
                                size=size,
                                fmt=fmt,
                                mips=struct.unpack_from("<I", d, p + 16 + 16)[0],
                                data=q + 5,
                            )
                        )
                        i = q + 5 + size
                        continue
        i += 1
    return found


if __name__ == "__main__":
    d = open(sys.argv[1], "rb").read()
    t = scan(d)
    print(len(t), "textures")
    from collections import Counter

    c = Counter((x["fmt"], round(x["size"] / (x["w"] * x["h"]), 3)) for x in t)
    for (f, r), k in sorted(c.items()):
        print(f"format {f}: size/pixels={r}  x{k}")
    for x in t[:12]:
        print(x["name"], x["w"], x["h"], x["size"], x["fmt"], x["mips"])

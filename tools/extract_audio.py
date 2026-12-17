#!/usr/bin/env python3
"""Pull the Ogg Vorbis streams out of a Big Bang Brain Games Unity 1.x data file.

The files are typeless serialized objects, but audio clips keep their Ogg stream
whole, so they can be found by the stream-start marker. Each is named after the
nearest preceding length-prefixed object name, when one is close by.
usage: extract_audio.py <sharedassets.assets> <out dir>
"""

import re, struct, sys, os


def names(d):
    out, i = [], 0
    while i < len(d) - 8:
        n = struct.unpack(">I", d[i : i + 4])[0]
        if 3 <= n <= 64 and i + 4 + n <= len(d):
            s = d[i + 4 : i + 4 + n]
            if all(32 <= c < 127 for c in s) and re.match(rb"[A-Za-z]", s[:1]):
                out.append((i, s.decode()))
                i += 4 + ((n + 3) & ~3)
                continue
        i += 1
    return out


def main(src, dst):
    d = open(src, "rb").read()
    os.makedirs(dst, exist_ok=True)
    starts = [m.start() for m in re.finditer(rb"OggS\x00\x02", d)]
    nm = names(d)
    for k, s in enumerate(starts):
        # an Ogg stream ends with a page flagged end-of-stream (header type 4)
        e = d.find(b"OggS\x00\x04", s)
        if e < 0:
            continue
        n = struct.unpack("<B", d[e + 26 : e + 27])[0]  # segment count of the last page
        size = 27 + n + sum(d[e + 27 : e + 27 + n])
        stream = d[s : e + size]
        near = [t for o, t in nm if o < s and s - o < 400000]
        base = re.sub(r"[^A-Za-z0-9_-]+", "_", near[-1]) if near else "clip"
        open(os.path.join(dst, f"{k:02d}_{base}.ogg"), "wb").write(stream)
    print(len(starts), "streams ->", dst)


if __name__ == "__main__":
    main(*sys.argv[1:3])

#!/usr/bin/env python3
"""Reader for the Unity 1.x serialized files of Big Bang Brain Games (big-endian, format 5).

Layout found by inspection:
  header: u32 metadata size, u32 file size, u32 format (5), u32 0
  object data (offsets are absolute in the file)
  metadata = the last <metadata size> bytes: 5 bytes, then type trees (i32 type id + nodes), then the object table
  node: type\0 name\0 then size, index, isArray, version, flags, numChildren (i32 BE each), then the children
  object table, 20-byte records: id, offset, size, type id (i32), u16 class id, u16 script index
  values are packed with no alignment; arrays are (i32 count, elements); strings are (i32 length, bytes)
"""

import struct, sys, collections


class Node:
    __slots__ = ("type", "name", "size", "array", "children")


def i32(d, o):
    return struct.unpack_from(">i", d, o)[0]


def read_cstr(d, p):
    e = d.index(b"\0", p)
    return d[p:e].decode("latin1"), e + 1


def read_node(d, p):
    n = Node()
    n.type, p = read_cstr(d, p)
    n.name, p = read_cstr(d, p)
    size, index, array, version, flags, nch = struct.unpack_from(">6i", d, p)
    p += 24
    n.size, n.array = size, array
    n.children = []
    for _ in range(nch):
        c, p = read_node(d, p)
        n.children.append(c)
    return n, p


class Serialized:
    def __init__(self, path):
        d = self.d = open(path, "rb").read()
        self.meta_size, self.file_size, self.version = struct.unpack_from(">3I", d, 0)
        m = len(d) - self.meta_size
        p = m + 5
        self.trees = {}
        # type trees run until the object table; a tree starts with an i32 type id followed by a plausible type name
        while True:
            tid = i32(d, p)
            q = p + 4
            nm = d[q : q + 3]
            if not (65 <= nm[0] <= 122):
                break
            node, p2 = read_node(d, q)
            self.trees[tid] = node
            p = p2
        self.table_start = p
        count = i32(d, p)
        p += 4
        self.base = 0
        self.objects = []
        while p + 20 <= len(d) and len(self.objects) < count:
            oid, off, size, tid, cls, scr = struct.unpack_from(">IIIiHH", d, p)
            if off + size > m or oid == 0 and off == 0:
                break
            self.objects.append(dict(id=oid, off=off, size=size, type=tid, cls=cls, script=scr))
            p += 20

    def read(self, obj):
        node = self.trees.get(obj["type"])
        if node is None:
            return None
        val, end = self.read_value(node, obj["off"] + self.base)
        return val, end - obj["off"] - self.base

    def read_value(self, node, p):
        d = self.d
        t = node.type
        if node.array:
            # children: size, data
            cnt = i32(d, p)
            p += 4
            elem = node.children[1]
            if elem.type in ("char", "UInt8", "SInt8") and not elem.children:
                v = d[p : p + cnt]
                return v, p + cnt
            out = []
            for _ in range(cnt):
                v, p = self.read_value(elem, p)
                out.append(v)
            return out, p
        if t == "string" or (node.children and node.children[0].array and t == "string"):
            ln = i32(d, p)
            p += 4
            return d[p : p + ln].decode("utf8", "replace"), p + ln
        if not node.children:
            if t in ("SInt32", "int"):
                return i32(d, p), p + 4
            if t in ("UInt32", "unsigned int"):
                return struct.unpack_from(">I", d, p)[0], p + 4
            if t == "float":
                return struct.unpack_from(">f", d, p)[0], p + 4
            if t == "double":
                return struct.unpack_from(">d", d, p)[0], p + 8
            if t in ("bool", "UInt8", "char"):
                return d[p], p + 1
            if t == "SInt8":
                return struct.unpack_from(">b", d, p)[0], p + 1
            if t in ("UInt16", "unsigned short"):
                return struct.unpack_from(">H", d, p)[0], p + 2
            if t in ("SInt16", "short"):
                return struct.unpack_from(">h", d, p)[0], p + 2
            if t in ("SInt64", "UInt64"):
                return struct.unpack_from(">q", d, p)[0], p + 8
            raise ValueError("unknown leaf type " + t + " " + node.name)
        res = {}
        for c in node.children:
            v, p = self.read_value(c, p)
            res[c.name] = v
        return res, p


if __name__ == "__main__":
    s = Serialized(sys.argv[1])
    print(len(s.trees), "type trees,", len(s.objects), "objects, table at", hex(s.table_start))
    bad = 0
    ok = 0
    cnt = collections.Counter()
    for o in s.objects:
        cnt[o["cls"]] += 1
        try:
            r = s.read(o)
        except Exception as e:
            r = None
        if r is None:
            bad += 1
            continue
        val, used = r
        if used == o["size"]:
            ok += 1
        else:
            bad += 1
    print("exact-size reads:", ok, "mismatch/failed:", bad)
    print(cnt.most_common(12))

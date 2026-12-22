#!/usr/bin/env python3
"""Bakes the faded Colts logo used behind share cards (QuestPDF cannot draw an image with opacity). Standard library only.

Usage: python3 scripts/fade_logo.py <logo.png> CloverleafTrack.Web/ShareCards/colts-logo-faded.png
Source logo: https://sportshub2-uploads.vnn-prod.zone/files/sites/308/2020/03/16094214/1825.png (header of coltsathletics.org).
Input must be an 8-bit RGBA, non-interlaced PNG. Every pixel becomes white; brighter pixels are more opaque.
"""
import struct
import sys
import zlib

MIN_ALPHA, MAX_ALPHA = 0.05, 0.22  # the green fill, the white outlines


def read_rgba(data):
    pos, idat, size = 8, b"", None
    while pos < len(data):
        length, kind = struct.unpack(">I4s", data[pos:pos + 8])
        body = data[pos + 8:pos + 8 + length]
        if kind == b"IHDR":
            width, height, depth, color, _, _, interlace = struct.unpack(">IIBBBBB", body)
            assert (depth, color, interlace) == (8, 6, 0), "need an 8-bit RGBA, non-interlaced PNG"
            size = width, height
        elif kind == b"IDAT":
            idat += body
        pos += length + 12
    width, height = size
    raw, stride, prev, out = zlib.decompress(idat), width * 4, bytearray(width * 4), bytearray()
    for y in range(height):
        start = y * (stride + 1)
        mode, row = raw[start], bytearray(raw[start + 1:start + 1 + stride])
        for i in range(stride):
            a = row[i - 4] if i >= 4 else 0
            b, c = prev[i], prev[i - 4] if i >= 4 else 0
            if mode == 1: pred = a
            elif mode == 2: pred = b
            elif mode == 3: pred = (a + b) // 2
            elif mode == 4:
                p = a + b - c
                pa, pb, pc = abs(p - a), abs(p - b), abs(p - c)
                pred = a if pa <= pb and pa <= pc else b if pb <= pc else c
            else: pred = 0
            row[i] = (row[i] + pred) & 255
        out += row
        prev = row
    return width, height, out


def chunk(kind, body):
    return struct.pack(">I", len(body)) + kind + body + struct.pack(">I", zlib.crc32(kind + body))


with open(sys.argv[1], "rb") as f:
    width, height, px = read_rgba(f.read())
rows = bytearray()
for y in range(height):
    rows.append(0)
    for i in range(y * width * 4, (y + 1) * width * 4, 4):
        light = (0.299 * px[i] + 0.587 * px[i + 1] + 0.114 * px[i + 2]) / 255
        rows += bytes((255, 255, 255, round(px[i + 3] * (MIN_ALPHA + (MAX_ALPHA - MIN_ALPHA) * light))))
with open(sys.argv[2], "wb") as f:
    f.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0))
            + chunk(b"IDAT", zlib.compress(bytes(rows), 9)) + chunk(b"IEND", b""))

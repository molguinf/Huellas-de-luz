"""Genera la textura de ruido del mundo (repetible, sin licencias). R: ruido grande, G: fino, B: estrellas."""
import os
import struct
import zlib

import numpy as np

S = 512
rng = np.random.default_rng(20261103)


def fbm(octaves, base):
    out = np.zeros((S, S))
    amp, total = 1.0, 0.0
    for o in range(octaves):
        n = base * 2 ** o
        grid = rng.random((n, n))
        idx = np.arange(S) * n / S
        i0 = idx.astype(int) % n
        i1 = (i0 + 1) % n
        f = idx - idx.astype(int)
        f = f * f * (3 - 2 * f)
        a = grid[np.ix_(i0, i0)]
        b = grid[np.ix_(i0, i1)]
        c = grid[np.ix_(i1, i0)]
        d = grid[np.ix_(i1, i1)]
        fx = f[None, :]
        fy = f[:, None]
        out += amp * ((a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy)
        total += amp
        amp *= 0.5
    out /= total
    return (out - out.min()) / (out.max() - out.min())


def write_png(path, rgb):
    h, w, _ = rgb.shape
    raw = b"".join(b"\x00" + rgb[y].tobytes() for y in range(h))

    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n")
        f.write(chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0)))
        f.write(chunk(b"IDAT", zlib.compress(raw, 9)))
        f.write(chunk(b"IEND", b""))


r = fbm(6, 4)
g = fbm(5, 16)
b = np.zeros((S, S))
for _ in range(900):  # estrellas: puntos de brillo variable
    y, x = rng.integers(0, S, 2)
    b[y, x] = rng.uniform(0.45, 1.0)
img = (np.stack([r, g, b], axis=-1) * 255).astype(np.uint8)
path = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "03_Materials", "Mundo1", "T_Ruido.png")
write_png(path, img)
print("ok", os.path.getsize(path))
